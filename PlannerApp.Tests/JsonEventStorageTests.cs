using PlannerApp;
using PlannerApp.Data;
using System;
using System.Collections.Generic;
using System.Text.Json;
using Xunit;

namespace PlannerApp.Tests
{
    public class JsonEventStorageTests : IDisposable
    {
        private readonly string _tmpDir;
        private readonly string _filePath;
        private readonly DateTime _baseDate = new DateTime(2026, 12, 8, 10, 0, 0);

        public JsonEventStorageTests()
        {
            _tmpDir = Path.Combine(Path.GetTempPath(), $"PlannerApp_Test_{Guid.NewGuid()}");
            _filePath = Path.Combine(_tmpDir, "events.json");
        }  

        public void Dispose()
        {
            if (Directory.Exists(_tmpDir))
                Directory.Delete(_tmpDir, true);
        }

        [Fact]
        public void LoadAll_FileDoesNotExist_ReturnsEmptyList()
        {
            JsonEventStorage storage = new JsonEventStorage(_filePath);

            List<Event> result = storage.LoadAll();

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public void SaveAllAndLoadAll_ValidEvents_PersistsAndRestoresAllProperties()
        {
            JsonEventStorage writer = new JsonEventStorage(_filePath);
            JsonEventStorage reader = new JsonEventStorage(_filePath);

            List<Event> eventsToSave = new List<Event>
            {
                new Event
                {
                    Name = "Client Meeting - Prievidza",
                    Category = "Work",
                    Description = "Proposal presentation",
                    Notes = "Bring contract",
                    Start = _baseDate,
                    End = _baseDate.AddHours(1),
                    IsAllDay = false
                },
                new Event
                {
                    Name = "Public Holiday",
                    Category = null!,
                    Description = null!,
                    Notes = null!,
                    Start = _baseDate.Date.AddDays(1),
                    End = null,
                    IsAllDay = true
                }
            };

            writer.SaveAll(eventsToSave);
            List<Event> loaded = reader.LoadAll();

            Assert.True(File.Exists(_filePath));
            Assert.Equal(2, loaded.Count);

            Assert.Equal(eventsToSave[0].Id, loaded[0].Id);
            Assert.Equal("Client Meeting - Prievidza", loaded[0].Name);
            Assert.Equal("Work", loaded[0].Category);
            Assert.Equal("Proposal presentation", loaded[0].Description);
            Assert.Equal("Bring contract", loaded[0].Notes);
            Assert.Equal(_baseDate, loaded[0].Start);
            Assert.Equal(_baseDate.AddHours(1), loaded[0].End);
            Assert.False(loaded[0].IsAllDay);

            Assert.Equal(eventsToSave[1].Id, loaded[1].Id);
            Assert.Equal("Public Holiday", loaded[1].Name);
            Assert.Null(loaded[1].Category);
            Assert.Null(loaded[1].Description);
            Assert.Null(loaded[1].Notes);
            Assert.Equal(_baseDate.Date.AddDays(1), loaded[1].Start);
            Assert.Null(loaded[1].End);
            Assert.True(loaded[1].IsAllDay);
        }

        [Fact]
        public void SaveAll_WhenFileAlreadyExists_OverwritesPreviousContent()
        {
            JsonEventStorage writer = new JsonEventStorage(_filePath);
            JsonEventStorage reader = new JsonEventStorage(_filePath);

            List<Event> initialEvents = new List<Event>
            {
                new Event {Name = "Old Event 1", Start = _baseDate, End = _baseDate.AddHours(1)},
                new Event {Name = "Old Event 2", Start = _baseDate.AddHours(2), End = _baseDate.AddHours(3)}
            };
            List<Event> updatedEvents = new List<Event>
            {
                new Event {Name = "New Event", Start = _baseDate.AddHours(4), End = _baseDate.AddHours(5)}
            };

            writer.SaveAll(initialEvents);
            writer.SaveAll(updatedEvents);
            List<Event> loaded = reader.LoadAll();

            Assert.Single(loaded);
            Assert.Equal(updatedEvents[0].Id, loaded[0].Id);
        }

        [Fact]
        public void SaveAll_EmptyList_ClearsStoredEvents()
        {
            JsonEventStorage writer = new JsonEventStorage(_filePath);
            JsonEventStorage reader = new JsonEventStorage(_filePath);

            List<Event> initialEvents = new List<Event>
            {
                new Event {Name = "Event To Clear", Start = _baseDate, End = _baseDate.AddHours(1)}
            };

            writer.SaveAll(initialEvents);
            writer.SaveAll(new List<Event>());
            List<Event> loaded = reader.LoadAll();

            Assert.True(File.Exists(_filePath));
            Assert.Empty(loaded);
        }

        [Fact]
        public void LoadAll_EmptyOrWhitespaceFile_ReturnsEmptyList()
        {
            JsonEventStorage storage = new JsonEventStorage(_filePath);
            Directory.CreateDirectory(_tmpDir);
            File.WriteAllText(_filePath, "   ");

            List<Event> loaded =  storage.LoadAll();

            Assert.NotNull(loaded);
            Assert.Empty(loaded);
        }

        [Fact]
        public void LoadAll_CorruptedJson_ThrowsJsonException()
        {
            JsonEventStorage storage = new JsonEventStorage(_filePath);
            Directory.CreateDirectory(_tmpDir);
            File.WriteAllText(_filePath, "{ invalid json");

            Assert.Throws<JsonException>(() => storage.LoadAll());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_InvalidFilePath_ThrowsArgumentException(string? invalidPath)
        {
            Assert.ThrowsAny<ArgumentException>(() => new JsonEventStorage(invalidPath!));
        }

        [Fact]
        public void SaveAll_NullEvents_ThrowsArgumentNullException()
        {
            JsonEventStorage storage = new JsonEventStorage(_filePath);
            Assert.Throws<ArgumentNullException>(() => storage.SaveAll(null!));
        }

        [Fact]
        public void LoadAll_JsonNullLiteral_ReturnsEmptyList()
        {
            JsonEventStorage storage = new JsonEventStorage(_filePath);
            Directory.CreateDirectory(_tmpDir);
            File.WriteAllText(_filePath, "null");

            List<Event> loaded = storage.LoadAll();

            Assert.NotNull(loaded);
            Assert.Empty(loaded);
        }
    }
}
