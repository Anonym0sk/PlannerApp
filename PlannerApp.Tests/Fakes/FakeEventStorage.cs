using PlannerApp.Data;
using System;

namespace PlannerApp.Tests.Fakes
{
    public class FakeEventStorage : IEventStorage
    {
        private List<Event> _storedEvents;
        public int SaveAllCount { get; private set; }

        public FakeEventStorage(IEnumerable<Event>? initialEvents = null)
        {
            if (initialEvents != null)
                _storedEvents = new List<Event>(initialEvents);
            else
                _storedEvents = new List<Event>();
        }

        public List<Event> LoadAll()
        {
            return CopyEvents(_storedEvents);
        }

        public void SaveAll(IEnumerable<Event> events)
        {
            _storedEvents = CopyEvents(events);
            SaveAllCount++;
        }

        private static List<Event> CopyEvents(IEnumerable<Event> source)
        {
            return source.Select(e => new Event
            {
                Id = e.Id,
                Name = e.Name,
                Category = e.Category,
                Description = e.Description,
                Notes = e.Notes,
                Start = e.Start,
                End = e.End,
                IsAllDay = e.IsAllDay
            }).ToList();
        }
    }
    public class NullReturningStorage : IEventStorage
    {
        public List<Event> LoadAll() => null!;
        public void SaveAll(IEnumerable<Event> events) { }
    }
}
