using System;
using System.IO;
using Labyrinthus.Core;
using NUnit.Framework;

namespace Labyrinthus.Tests
{
    public class FileStoreTests
    {
        string dir;

        [SetUp]
        public void SetUp()
        {
            // Klasör henüz yok: ilk yazma oluşturmalı.
            dir = Path.Combine(Path.GetTempPath(), "labyrinthus-tests-" + Guid.NewGuid().ToString("N"), "store");
        }

        [TearDown]
        public void TearDown()
        {
            var root = Path.GetDirectoryName(dir);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void WriteThenReadReturnsTheSameText()
        {
            var store = new FileStore(dir);
            const string json = "{\"ad\": \"Çırak büyücü\", \"epsilon\": 0.25}";

            store.Write("fresh.json", json);

            Assert.That(store.Exists("fresh.json"), Is.True);
            Assert.That(store.ReadOrNull("fresh.json"), Is.EqualTo(json));
            Assert.That(new FileStore(dir).ReadOrNull("fresh.json"), Is.EqualTo(json), "Yeni bir FileStore da okuyabilmeli.");
        }

        [Test]
        public void FileIsUtf8WithoutBom()
        {
            var store = new FileStore(dir);
            store.Write("a.txt", "ş");

            var bytes = File.ReadAllBytes(store.PathOf("a.txt"));
            Assert.That(bytes, Is.EqualTo(new byte[] { 0xC5, 0x9F }));
        }

        [Test]
        public void WriteOverwritesAndLeavesNoTempFile()
        {
            var store = new FileStore(dir);
            store.Write("fresh.json", "eski uzun içerik");
            store.Write("fresh.json", "yeni");

            Assert.That(store.ReadOrNull("fresh.json"), Is.EqualTo("yeni"));
            Assert.That(Directory.GetFiles(dir), Is.EqualTo(new[] { store.PathOf("fresh.json") }));
        }

        [Test]
        public void MissingFileReadsAsNull()
        {
            var store = new FileStore(dir);
            Assert.That(store.ReadOrNull("fresh.json"), Is.Null);
            Assert.That(store.Exists("fresh.json"), Is.False);
        }

        [Test]
        public void InterruptedWriteIsRecoveredFromTheTempFile()
        {
            // Asıl dosya silinmiş, geçici dosya taşınamadan kesilmiş.
            var store = new FileStore(dir);
            Directory.CreateDirectory(dir);
            File.WriteAllText(store.PathOf("fresh.json") + ".tmp", "tam yazılmış");

            Assert.That(store.Exists("fresh.json"), Is.True);
            Assert.That(store.ReadOrNull("fresh.json"), Is.EqualTo("tam yazılmış"));

            store.Write("fresh.json", "sonraki kayıt");
            Assert.That(store.ReadOrNull("fresh.json"), Is.EqualTo("sonraki kayıt"));
            Assert.That(File.Exists(store.PathOf("fresh.json") + ".tmp"), Is.False);
        }

        [Test]
        public void DeleteRemovesTheFile()
        {
            var store = new FileStore(dir);
            store.Write("fresh.json", "x");

            Assert.That(store.Delete("fresh.json"), Is.True);
            Assert.That(store.ReadOrNull("fresh.json"), Is.Null);
            Assert.That(store.Delete("fresh.json"), Is.False);
        }

        [Test]
        public void SyncRunsAfterEveryWriteAndDelete()
        {
            int syncs = 0;
            var store = new FileStore(dir, () => syncs++);

            store.Write("fresh.json", "1");
            store.Write("fresh.json", "2");
            Assert.That(syncs, Is.EqualTo(2));

            store.ReadOrNull("fresh.json");
            Assert.That(syncs, Is.EqualTo(2), "Okuma senkron gerektirmez.");

            store.Delete("fresh.json");
            store.Delete("fresh.json"); // dosya yok: değişiklik yok
            Assert.That(syncs, Is.EqualTo(3));
        }

        [Test]
        public void FileNamesCannotLeaveTheFolder()
        {
            var store = new FileStore(dir);
            foreach (var bad in new[] { "", ".", "..", "../x.json", "alt/x.json", @"alt\x.json" })
                Assert.Throws<ArgumentException>(() => store.PathOf(bad), bad);
        }
    }
}
