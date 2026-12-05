using System;

namespace Labyrinthus.Core
{
    /// <summary>Büyücünün ödülleri (Prototipten Öğrenilenler, bölüm 7).</summary>
    public static class WizardRewards
    {
        /// <summary>En yakın açık çıkışa mesafe değişimi başına (uzaklaşma +, yaklaşma −; simetrik).</summary>
        public const float DistanceChange = 0.05f;
        public const float PlayerDamaged = 1f;
        public const float PlayerDied = 5f;
        /// <summary>Öldürmekten düşük: 5 iken model sadece duvarla oyalamayı öğreniyordu.</summary>
        public const float TimeUp = 2f;
        public const float PlayerEscaped = -5f;
        /// <summary>Cooldown'daki ya da geçersiz aksiyon (maskeleme yok, model öğreniyor).</summary>
        public const float WastedAction = -0.1f;
        public const float OrbCut = -0.2f;

        public static float ForOutcome(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.Died: return PlayerDied;
                case Outcome.TimeUp: return TimeUp;
                case Outcome.Escaped: return PlayerEscaped;
                default: return 0f;
            }
        }
    }

    /// <summary>
    /// Büyücünün karar döngüsü (bölüm 9). Bir tur için kuruluyor; her <c>sim.Step</c>'ten sonra <see cref="Tick"/> çağrılıyor.
    /// Her 0,5 sn'de (simülasyon zamanıyla) bir karar:
    ///   1. girdiler oluşturulur,
    ///   2. önceki karardan beri oluşan ödüller toplanır (mesafe değişimi, hasar, kesilen küre, önceki aksiyonun cezası),
    ///   3. eğitim açıksa (önceki girdi, önceki aksiyon, ödül, şimdiki girdi, false) kaydedilir ve bir eğitim adımı atılır,
    ///   4. yeni aksiyon epsilon-greedy ile seçilip <c>sim.Execute</c> ile uygulanır; Ok değilse ceza bir sonraki deneyime yazılır.
    /// Tur bitince son deneyim (karar aralığı dolmasa da) <c>done = true</c> ve tur sonu ödülüyle kaydedilir.
    /// Aksiyon seçiminde kural yok, sadece ağ ve epsilon. Model, <see cref="RoundFinished"/> olduktan sonra kaydedilmeli.
    /// </summary>
    public sealed class WizardBrain
    {
        public const float DecisionInterval = 0.5f;

        readonly Sim sim;
        readonly DqnAgent agent;
        readonly ObservationBuilder observations;
        readonly float fixedEpsilon;

        float[] state = new float[ObservationBuilder.Size];      // son kararın girdisi
        float[] nextState = new float[ObservationBuilder.Size];
        bool hasDecision;
        int previousAction;
        float lastDecisionTime;
        int previousNearestExit = -1;
        float pendingReward;

        /// <param name="training">Sıfırdan ("Çırak") modda true: eğitim epsilonu ve her kararda eğitim.
        /// Eğitimli ("Usta") modda false: <paramref name="epsilon"/> (zorluk epsilonu) ile oynar, öğrenmez.</param>
        public WizardBrain(Sim sim, DqnAgent agent, bool training, float epsilon = 0f)
        {
            this.sim = sim ?? throw new ArgumentNullException(nameof(sim));
            this.agent = agent ?? throw new ArgumentNullException(nameof(agent));
            if (agent.StateSize != ObservationBuilder.Size || agent.ActionCount != WizardActions.Count)
                throw new ArgumentException("Ajanın ağı büyücüye uymuyor.", nameof(agent));

            IsTraining = training;
            fixedEpsilon = epsilon;
            observations = new ObservationBuilder(sim.Map);

            sim.Damaged += OnDamaged;
            sim.Events += OnSimEvent;
        }

        /// <summary>Zorluk epsilonu (eğitimli mod): Kolay 0,3, Orta 0,1, Zor 0.</summary>
        public static float EpsilonFor(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return 0.3f;
                case Difficulty.Normal: return 0.1f;
                case Difficulty.Hard: return 0f;
                default: throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, null);
            }
        }

        public bool IsTraining { get; }

        /// <summary>Şu anki epsilon: eğitimde ajanın eğitim epsilonu, değilse sabit zorluk epsilonu.</summary>
        public float Epsilon => IsTraining ? agent.TrainingEpsilon : fixedEpsilon;

        /// <summary>Tur bitti ve son deneyim kaydedildi; model artık kaydedilebilir.</summary>
        public bool RoundFinished { get; private set; }

        /// <summary>Bu turdaki karar sayısı.</summary>
        public int Decisions { get; private set; }

        /// <summary>Son seçilen aksiyon ve sonucu (debug paneli için). Henüz karar yoksa Wait / Ok.</summary>
        public WizardAction LastAction { get; private set; } = WizardAction.Wait;
        public ActionResult LastResult { get; private set; } = ActionResult.Ok;

        /// <summary>Bu turda deneyimlere yazılan ödüllerin toplamı.</summary>
        public float EpisodeReward { get; private set; }

        readonly int[] actionCounts = new int[WizardActions.Count];

        /// <summary>Bu turda aksiyonun kaç kez seçildiği (sonucu ne olursa olsun; ön eğitim log'u için).</summary>
        public int ActionCount(WizardAction action) => actionCounts[(int)action];

        /// <summary>Testler için: aksiyonu ağ yerine bu seçer. Oyunda kullanılmıyor.</summary>
        internal Func<float[], int> PolicyOverride;

        /// <summary>Testler için: her deneyim (aksiyon, ödül, done) kaydedilirken çağrılır; eğitim kapalıyken de.</summary>
        internal Action<int, float, bool> ExperienceRecorded;

        /// <summary>Her sim.Step'ten sonra çağrılır.</summary>
        public void Tick()
        {
            if (RoundFinished) return;
            if (sim.IsOver)
            {
                FinishRound();
                return;
            }
            if (hasDecision && sim.ElapsedTime - lastDecisionTime < DecisionInterval - Sim.TimeEpsilon) return;

            Decide();
        }

        void Decide()
        {
            observations.Build(sim, nextState);
            CollectDistanceReward();
            if (hasDecision) Record(false);
            else pendingReward = 0f; // ilk karardan önceki olaylar büyücünün bir aksiyonunun sonucu değil

            int action = PolicyOverride != null ? PolicyOverride(nextState) : agent.SelectAction(nextState, Epsilon);
            var result = sim.Execute((WizardAction)action);
            if (result != ActionResult.Ok) pendingReward += WizardRewards.WastedAction;

            LastAction = (WizardAction)action;
            LastResult = result;
            previousAction = action;
            lastDecisionTime = sim.ElapsedTime;
            hasDecision = true;
            Decisions++;
            actionCounts[action]++;
            Swap();
        }

        void FinishRound()
        {
            RoundFinished = true;
            sim.Damaged -= OnDamaged;
            sim.Events -= OnSimEvent;

            // Hiç karar verilmeden biten turda kaydedilecek deneyim yok.
            if (!hasDecision) return;

            observations.Build(sim, nextState);
            CollectDistanceReward();
            pendingReward += WizardRewards.ForOutcome(sim.Outcome);
            Record(true);
            if (IsTraining) agent.EndEpisode();
        }

        void Record(bool done)
        {
            float reward = pendingReward;
            pendingReward = 0f;
            EpisodeReward += reward;
            if (IsTraining) agent.Observe(state, previousAction, reward, nextState, done);
            ExperienceRecorded?.Invoke(previousAction, reward, done);
        }

        void CollectDistanceReward()
        {
            int nearest = observations.NearestOpenExitDistance;
            if (nearest >= 0 && previousNearestExit >= 0)
                pendingReward += WizardRewards.DistanceChange * (nearest - previousNearestExit);
            previousNearestExit = nearest;
        }

        void Swap()
        {
            var t = state;
            state = nextState;
            nextState = t;
        }

        void OnDamaged(int livesLeft) => pendingReward += WizardRewards.PlayerDamaged;

        void OnSimEvent(SimEvent e)
        {
            if (e.Type == SimEventType.OrbExploded && e.Value == (int)OrbEndReason.Cut)
                pendingReward += WizardRewards.OrbCut;
        }
    }
}
