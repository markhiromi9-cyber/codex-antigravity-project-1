using System.Collections.Generic;

namespace CrimsonKagura
{
    public sealed class AttackTokenCoordinator
    {
        readonly HashSet<int> owners = new HashSet<int>();
        public bool Claim(int id) => owners.Contains(id) || (owners.Count < 2 && owners.Add(id));
        public void Release(int id) => owners.Remove(id);
    }
}
