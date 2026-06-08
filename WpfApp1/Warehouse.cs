using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfApp1
{
    public class Warehouse
    {
        private int stock;
        private readonly object _lock = new object();

        public Warehouse(int initialStock)
        {
            stock = initialStock;
        }
        public int WarehouseCount { get; private set; }

        public bool TakeProduct()
        {
            lock (_lock)
            {
                if (stock > 0)
                {
                    stock--;
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }

        public int GetStock()
        {
            lock (_lock)
                return stock;
        }
    }
}
