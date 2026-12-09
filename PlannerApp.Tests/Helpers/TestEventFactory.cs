using System;
using PlannerApp;

namespace PlannerApp.Tests.Helpers
{
    public static class TestEventFactory
    {
        public static readonly DateTime BaseDate = new DateTime(2026, 12, 1, 12, 0, 0);

        private const string DefaultName = "Bird watching";
        private const string DefaultCategory = "Hobby";
        private const string DefaultDescription = "Today i wanna see a raven";
        private const string DefaultNotes = "Prepare camera";

        public static Event CreateEvent(
            Guid? id = null,
            string name = DefaultName,
            string category = DefaultCategory,
            string description = DefaultDescription,
            string notes = DefaultNotes,
            DateTime? start = null,
            DateTime? end = null,
            bool isAllDay = false)
        {
            DateTime actualStart = start ?? BaseDate;
            if (!isAllDay && end == null)
                end = actualStart.AddHours(1);

            return new Event
            {
                Id = id ?? Guid.NewGuid(),
                Name = name,
                Category = category,
                Description = description,
                Notes = notes,
                Start = actualStart,
                End = end,
                IsAllDay = isAllDay
            };
        }

        public static Event CreateAllDayEvent(
            Guid? id = null,
            string name = DefaultName,
            string category = DefaultCategory,
            string description = DefaultDescription,
            string notes = DefaultNotes,
            DateTime? start = null,
            DateTime? end = null)
        {
            return CreateEvent(
                id: id,
                name: name,
                category: category,
                description: description,
                notes: notes,
                start: start,
                end: end,
                isAllDay: true);
        }

        public static Event CreateOpenEndedEvent(
            Guid? id = null,
            string name = DefaultName,
            string category = DefaultCategory,
            string description = DefaultDescription,
            string notes = DefaultNotes,
            DateTime? start = null,
            bool isAllDay = false)
        {
            Event e = CreateEvent(
                id: id,
                name: name,
                category: category,
                description: description,
                notes: notes,
                start: start,
                isAllDay: isAllDay);

            e.End = null;
            return e;
        }
    }
}