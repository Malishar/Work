using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreSimulation
{
    public class Customer
    {
        public int Id { get; }
        public bool IsPriority { get; }

        public Customer(int id, bool isPriority = false)
        {
            Id = id;
            IsPriority = isPriority;
        }

        public override string ToString()
        {
            return $"Покупатель {Id}{(IsPriority ? " (приоритетный)" : "")}";
        }
    }
}
