using PeachtreeBus.Subscriptions;

namespace PeachtreeBus.Example.Subscriptions
{
    public static class Topics
    {
        public static readonly Topic Announcements = new(nameof(Announcements));
    }
}
