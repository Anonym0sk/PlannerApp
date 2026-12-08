using System;

namespace PlannerApp.Data
{
    public interface IEventStorage
    {
        List<Event> LoadAll();
        void SaveAll(IEnumerable<Event> events);
    }
}
