namespace Labyrinthus.Core
{
    // Sahibi: İsmail (feature/maze-core, feature/input-effects).
    // Hareket, can, dokunulmazlık, kılıç, süre ve girdi katmanı burada.
    public sealed partial class Sim
    {
        /// <summary>Oyuncunun durduğu ya da hareketin başladığı kare.</summary>
        public Int2 PlayerTile { get; private set; }
        public Int2 MoveFrom { get; private set; }
        public Int2 MoveTo { get; private set; }
        /// <summary>0–1 arası, MoveFrom'dan MoveTo'ya ilerleme.</summary>
        public float MoveProgress { get; private set; }
        public bool IsMoving { get; private set; }

        /// <summary>Hareket sırasında yolun yarısı geçilince hedef kare. Diken, buz, küre ve model buna bakar.</summary>
        public Int2 PlayerCurrentTile => IsMoving && MoveProgress >= 0.5f ? MoveTo : MoveFrom;

        /// <summary>Çizim için kare cinsinden kesirli konum.</summary>
        public float PlayerX => MoveFrom.X + (MoveTo.X - MoveFrom.X) * MoveProgress;
        public float PlayerY => MoveFrom.Y + (MoveTo.Y - MoveFrom.Y) * MoveProgress;

        public Direction LastMoveDirection { get; private set; } = Direction.None;

        public int Lives { get; private set; }
        public bool IsInvulnerable => invulnerableLeft > 0f;
        public bool SwordReady => swordCooldownLeft <= 0f;

        /// <summary>Oyuncunun hız çarpanı: buzdaysa Config.IceSpeedMultiplier, değilse 1.</summary>
        public float SpeedMultiplier => IsOnIce ? Config.IceSpeedMultiplier : 1f;

        public float TimeLeft { get; private set; }
        public float ElapsedTime { get; private set; }

        float invulnerableLeft;
        float swordCooldownLeft;

        void InitPlayer(Int2 spawn)
        {
            PlayerTile = spawn;
            MoveFrom = spawn;
            MoveTo = spawn;
            MoveProgress = 0f;
            IsMoving = false;
            Lives = Config.MaxLives;
            TimeLeft = Config.RoundTime;
            ElapsedTime = 0f;
            invulnerableLeft = 0f;
            swordCooldownLeft = 0f;
        }

        // ---------------------------------------------------------------- Can

        /// <summary>Oyuncuya 1 hasar. Dokunulmazsa ya da tur bittiyse false.</summary>
        public bool TryDamage()
        {
            if (IsOver || IsInvulnerable) return false;

            Lives--;
            invulnerableLeft = Config.InvulnerabilityTime;
            RaiseDamaged(Lives);
            Emit(SimEventType.PlayerDamaged, PlayerCurrentTile, Lives);

            if (Lives <= 0) EndRound(Outcome.Died);
            return true;
        }

        void TickPlayerTimers(float dt)
        {
            invulnerableLeft = CountDown(invulnerableLeft, dt);
            swordCooldownLeft = CountDown(swordCooldownLeft, dt);
        }

        // ---------------------------------------------------------------- Girdi katmanı

        /// <summary>Ters tuş aktifse yönü çevirir. Bot da insan da buradan geçer.</summary>
        Direction ApplyInputEffects(Direction input)
        {
            return IsReversed ? input.Opposite() : input;
        }

        // ---------------------------------------------------------------- Hareket

        // Bir Step'te en fazla kaç kare geçilebileceğinin güvenlik sınırı (sonsuz döngüye karşı).
        const int MaxTilesPerStep = 8;

        /// <summary>
        /// Kare tabanlı hareket. Yön sadece kare merkezindeyken okunur; hareket başladıysa tuş bırakılsa da
        /// kare tamamlanır. Bir karede artan süre bir sonraki kareye aktarılır, böylece kareler arasında takılma olmaz.
        /// </summary>
        void StepMovement(float dt, Direction input)
        {
            float remaining = dt;

            for (int i = 0; i < MaxTilesPerStep && remaining > TimeEpsilon; i++)
            {
                if (!IsMoving)
                {
                    if (input == Direction.None) return;

                    var target = PlayerTile + input.ToInt2();
                    if (IsBlocked(target)) return;

                    LastMoveDirection = input;
                    MoveFrom = PlayerTile;
                    MoveTo = target;
                    MoveProgress = 0f;
                    IsMoving = true;
                }

                // Hız her karede yeniden okunur: oyuncu buza girip çıkınca hemen etkilenir.
                float speed = Config.PlayerSpeed * SpeedMultiplier;
                float timeToArrive = (1f - MoveProgress) / speed;

                if (remaining + TimeEpsilon < timeToArrive)
                {
                    MoveProgress += remaining * speed;
                    return;
                }

                remaining -= timeToArrive;
                ArriveAtTile();
                if (IsOver) return;
            }
        }

        void ArriveAtTile()
        {
            PlayerTile = MoveTo;
            MoveFrom = MoveTo;
            MoveProgress = 0f;
            IsMoving = false;

            int exitIndex = Map.ExitIndexAt(PlayerTile);
            if (exitIndex >= 0) EndRound(Outcome.Escaped, exitIndex);
        }

        // ---------------------------------------------------------------- Kılıç

        void StepSword(bool swordPressed)
        {
            if (!swordPressed || !SwordReady) return;

            swordCooldownLeft = Config.SwordCooldown;
            Emit(SimEventType.SwordSwing, PlayerCurrentTile);
            TryCutOrb();
        }

        // ---------------------------------------------------------------- Süre

        void StepRoundTimer(float dt)
        {
            ElapsedTime += dt;
            TimeLeft = CountDown(TimeLeft, dt);
            if (TimeLeft <= 0f) EndRound(Outcome.TimeUp);
        }
    }
}
