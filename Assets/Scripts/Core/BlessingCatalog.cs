using System;
using System.Collections.Generic;

namespace CrimsonKagura
{
    public enum Charm { Inari, Thunder, Mirror, Moon, Storm, Blossom }
    public sealed class BlessingCatalog
    {
        readonly HashSet<Charm> owned = new HashSet<Charm>();
        public bool Has(Charm charm) => owned.Contains(charm);
        public bool Add(Charm charm) => owned.Add(charm);
        public Charm[] Draw(Random rng)
        {
            var choices = new List<Charm>();
            foreach (Charm charm in Enum.GetValues(typeof(Charm))) if (!Has(charm)) choices.Add(charm);
            for (int i = choices.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (choices[i], choices[j]) = (choices[j], choices[i]);
            }
            return choices.GetRange(0, Math.Min(3, choices.Count)).ToArray();
        }
    }
}
