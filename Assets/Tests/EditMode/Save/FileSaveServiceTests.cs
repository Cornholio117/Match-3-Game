using System;
using System.IO;
using Game.Runtime.Save;
using NUnit.Framework;

namespace Game.Tests.EditMode.Save
{
    public sealed class FileSaveServiceTests
    {
        private string _folder;
        private FileSaveService _service;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "geoCrushTests", Guid.NewGuid().ToString("N"));
            _service = new FileSaveService(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
                Directory.Delete(_folder, true);
        }

        [Test]
        public void SaveThenTryLoad_ReturnsTheSameText()
        {
            _service.Save("progress", "{\"a\":1}");

            var found = _service.TryLoad("progress", out var json);

            Assert.That(found, Is.True);
            Assert.That(json, Is.EqualTo("{\"a\":1}"));
        }

        [Test]
        public void TryLoad_NothingSaved_ReturnsFalseAndNullText()
        {
            var found = _service.TryLoad("progress", out var json);

            Assert.That(found, Is.False);
            Assert.That(json, Is.Null);
        }

        [Test]
        public void Save_Twice_KeepsTheLatest()
        {
            _service.Save("progress", "first");
            _service.Save("progress", "second");

            _service.TryLoad("progress", out var json);

            Assert.That(json, Is.EqualTo("second"));
        }

        [Test]
        public void Save_LeavesNoTemporaryFileBehind()
        {
            _service.Save("progress", "one");
            _service.Save("progress", "two");

            Assert.That(Directory.GetFiles(_folder), Is.EqualTo(new[] { Path.Combine(_folder, "progress.json") }));
        }

        [Test]
        public void TryLoad_AStaleTemporaryFileFromACrash_IsIgnored()
        {
            // A crash in the middle of saving leaves a half-written temporary file next to the good save.
            _service.Save("progress", "good save");
            File.WriteAllText(Path.Combine(_folder, "progress.json.tmp"), "half writ");

            _service.TryLoad("progress", out var json);

            Assert.That(json, Is.EqualTo("good save"));
        }

        [Test]
        public void Save_WhenAStaleTemporaryFileExists_StillSavesCorrectly()
        {
            _service.Save("progress", "old");
            File.WriteAllText(Path.Combine(_folder, "progress.json.tmp"), "half writ");

            _service.Save("progress", "new");

            _service.TryLoad("progress", out var json);
            Assert.That(json, Is.EqualTo("new"));
            Assert.That(File.Exists(Path.Combine(_folder, "progress.json.tmp")), Is.False);
        }

        [Test]
        public void Save_WhenTheTemporaryFileCannotBeWritten_LeavesThePreviousSaveIntact()
        {
            // The whole point of the temporary file: if writing fails half way (full disk, crash), the good save survives.
            // A directory sitting where the temporary file should go makes the write fail.
            _service.Save("progress", "good save");
            Directory.CreateDirectory(Path.Combine(_folder, "progress.json.tmp"));

            Assert.Catch(() => _service.Save("progress", "new data that never lands"));

            _service.TryLoad("progress", out var json);
            Assert.That(json, Is.EqualTo("good save"));
        }

        [Test]
        public void Save_CreatesTheFolderWhenItDoesNotExistYet()
        {
            Assert.That(Directory.Exists(_folder), Is.False);

            _service.Save("progress", "x");

            Assert.That(Directory.Exists(_folder), Is.True);
        }

        [Test]
        public void Save_TextWithNewlinesAndNonAsciiCharacters_RoundTrips()
        {
            const string text = "line one\nline two\r\nשלום ★ é";

            _service.Save("progress", text);
            _service.TryLoad("progress", out var json);

            Assert.That(json, Is.EqualTo(text));
        }

        [Test]
        public void Delete_RemovesTheSaveAndAnyTemporaryFile()
        {
            _service.Save("progress", "x");
            File.WriteAllText(Path.Combine(_folder, "progress.json.tmp"), "half");

            _service.Delete("progress");

            Assert.That(_service.TryLoad("progress", out _), Is.False);
            Assert.That(Directory.GetFiles(_folder), Is.Empty);
        }

        [Test]
        public void Delete_NothingThere_DoesNothingAndDoesNotThrow()
        {
            Assert.DoesNotThrow(() => _service.Delete("progress"));
        }

        [TestCase("")]
        [TestCase("../evil")]
        [TestCase("a/b")]
        [TestCase("a\\b")]
        [TestCase("with space")]
        [TestCase("..")]
        public void Keys_ThatCouldLeaveTheSaveFolder_AreRejected(string key)
        {
            Assert.Throws<ArgumentException>(() => _service.Save(key, "x"));
            Assert.Throws<ArgumentException>(() => _service.TryLoad(key, out _));
            Assert.Throws<ArgumentException>(() => _service.Delete(key));
        }

        [TestCase("progress")]
        [TestCase("progress.corrupt")]
        [TestCase("settings-v2_a")]
        public void Keys_WithLettersDigitsDotsDashesAndUnderscores_AreAccepted(string key)
        {
            Assert.DoesNotThrow(() => _service.Save(key, "x"));
        }

        [Test]
        public void Constructor_EmptyFolder_Throws()
        {
            Assert.Throws<ArgumentException>(() => new FileSaveService(""));
        }
    }
}
