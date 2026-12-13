namespace Lantern.Repository;

internal sealed class FamilyCache
{
    private readonly Dictionary<string, LinkedList<string>> plansByClass = [];
    private readonly Lock gate = new();

    public CancellationTokenSource Expiry { get; } = new();

    public IReadOnlyList<string> Keep(string classKey, string planKey, int limit)
    {
        lock (gate)
        {
            if (!plansByClass.TryGetValue(classKey, out var plans))
            {
                plans = new LinkedList<string>();
                plansByClass[classKey] = plans;
            }

            plans.Remove(planKey);
            plans.AddFirst(planKey);
            var evicted = new List<string>();
            while (plans.Count > limit && plans.Last is { } oldest)
            {
                evicted.Add(oldest.Value);
                plans.RemoveLast();
            }

            return evicted;
        }
    }

    public void Touch(string classKey, string planKey)
    {
        lock (gate)
        {
            if (plansByClass.TryGetValue(classKey, out var plans) && plans.Remove(planKey))
            {
                plans.AddFirst(planKey);
            }
        }
    }

    public void Drop(string classKey, string planKey)
    {
        lock (gate)
        {
            if (plansByClass.TryGetValue(classKey, out var plans))
            {
                plans.Remove(planKey);
            }
        }
    }
}
