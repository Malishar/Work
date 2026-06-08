using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using WpfApp1;

namespace StoreSimulation
{
    public class Store
    {
        private Queue<Customer> dept1Queue = new Queue<Customer>();
        private Queue<Customer> dept2Queue = new Queue<Customer>();

        public int Dept1ServedCount { get; private set; } = 0;
        public int Dept2ServedCount { get; private set; } = 0;
        public int WarehouseCount { get; private set; } = 100000; // Начальное количество товара на складе

        public void EnqueueCustomerToDept1(Customer customer)
        {
            if (customer.IsPriority)
                dept1Queue = new Queue<Customer>(InsertPriority(dept1Queue, customer));
            else
                dept1Queue.Enqueue(customer);
        }

        public void EnqueueCustomerToDept2(Customer customer)
        {
            if (customer.IsPriority)
                dept2Queue = new Queue<Customer>(InsertPriority(dept2Queue, customer));
            else
                dept2Queue.Enqueue(customer);
        }

        private IEnumerable<Customer> InsertPriority(Queue<Customer> queue, Customer priorityCustomer)
        {
            var list = new List<Customer>();
            bool inserted = false;
            foreach (var c in queue)
            {
                if (!inserted && !c.IsPriority)
                {
                    list.Add(priorityCustomer);
                    inserted = true;
                }
                list.Add(c);
            }
            if (!inserted) list.Add(priorityCustomer);
            return list;
        }

        public void ProcessQueues(BackgroundWorker worker)
        {
            // Обработка отдела 1
            if (dept1Queue.Count > 0 && WarehouseCount > 0)
            {
                var customer = dept1Queue.Dequeue();
                Dept1ServedCount++;
                WarehouseCount = Math.Max(0, WarehouseCount - 1);

                worker.ReportProgress(0, new SimulationUpdate
                {
                    Message = $"Обслужен {(customer.IsPriority ? "приоритетный " : "")}покупатель {customer.Id} в отделе 1",
                    Dept1Served = Dept1ServedCount,
                    WarehouseCount = WarehouseCount
                });
            }

            // Обработка отдела 2
            if (dept2Queue.Count > 0 && WarehouseCount > 0)
            {
                var customer = dept2Queue.Dequeue();
                Dept2ServedCount++;
                WarehouseCount = Math.Max(0, WarehouseCount - 1);

                worker.ReportProgress(0, new SimulationUpdate
                {
                    Message = $"Обслужен {(customer.IsPriority ? "приоритетный " : "")}покупатель {customer.Id} в отделе 2",
                    Dept2Served = Dept2ServedCount,
                    WarehouseCount = WarehouseCount
                });
            }
        }

        public List<Customer> GetDept1Queue()
        {
            return new List<Customer>(dept1Queue);
        }

        public List<Customer> GetDept2Queue()
        {
            return new List<Customer>(dept2Queue);
        }

        public int GetDept1QueueCount() => dept1Queue.Count;
        public int GetDept2QueueCount() => dept2Queue.Count;
    }
}
