using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Hanuman.Core
{
    /// <summary>Put on a class to make its name usable in level, foe and chapter files. Nothing else has to be registered.</summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
    public sealed class NamedAttribute : Attribute { public readonly string Name; public NamedAttribute(string name) { Name = name; } }

    /// <summary>All classes of one kind that carry a name.</summary>
    public sealed class Catalog<T> where T : class
    {
        Dictionary<string, Type> types;
        Dictionary<string, Type> Types => types ?? (types = Scan());
        static Dictionary<string, Type> Scan()
        {
            var d = new Dictionary<string, Type>(); string core = typeof(Registry).Assembly.GetName().Name;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) if (a == typeof(Registry).Assembly || a.GetReferencedAssemblies().Any(r => r.Name == core))
                foreach (var t in a.GetTypes()) if (!t.IsAbstract && typeof(T).IsAssignableFrom(t)) foreach (var n in t.GetCustomAttributes<NamedAttribute>(false)) d[n.Name] = t;
            return d;
        }
        public bool Has(string n) => n != null && Types.ContainsKey(n);
        public string Names => string.Join(", ", Types.Keys.OrderBy(k => k));
        public IEnumerable<string> All => Types.Keys.OrderBy(k => k);
        public T Make(string n) => Has(n) ? (T)Activator.CreateInstance(Types[n]) : throw new ContentException($"Unknown {typeof(T).Name.ToLowerInvariant()} '{n}'. Known: {Names}");
    }
    public static class Registry
    {
        public static readonly Catalog<Entity> Entities = new Catalog<Entity>();
        public static readonly Catalog<FoeBehaviour> Behaviours = new Catalog<FoeBehaviour>();
        public static readonly Catalog<Stage> Stages = new Catalog<Stage>();
        public static readonly Catalog<FlightBoss> Bosses = new Catalog<FlightBoss>();
        public static readonly Catalog<Panel> Panels = new Catalog<Panel>();
        public static readonly Catalog<MenuAction> Actions = new Catalog<MenuAction>();
        public static readonly Catalog<Effect> Effects = new Catalog<Effect>();
    }
}
