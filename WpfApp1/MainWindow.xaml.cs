using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace StoreSimulation
{
    public partial class MainWindow : Window
    {
        private Store store;
        private BackgroundWorker simulationWorker;
        private DateTime currentTime;
        private bool isLunchBreak = false;
        private readonly object fileLock = new object();
        private string logFilePath = "store_log.txt";

        public MainWindow()
        {
            InitializeComponent();
            InitializeSimulationWorker();
            ClearLogFile();
        }

        private void InitializeSimulationWorker()
        {
            simulationWorker = new BackgroundWorker
            {
                WorkerReportsProgress = true,
                WorkerSupportsCancellation = true
            };

            simulationWorker.DoWork += SimulationWorker_DoWork;
            simulationWorker.ProgressChanged += SimulationWorker_ProgressChanged;
            simulationWorker.RunWorkerCompleted += SimulationWorker_RunWorkerCompleted;
        }

        private void ClearLogFile()
        {
            try
            {
                lock (fileLock)
                {
                    File.WriteAllText(logFilePath, string.Empty);
                }
            }
            catch (Exception ex)
            {
                LogMessage($"Ошибка при очистке файла лога: {ex.Message}");
            }
        }

        private void StartSimulation_Click(object sender, RoutedEventArgs e)
        {
            if (!simulationWorker.IsBusy)
            {
                store = new Store();
                currentTime = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 9, 0, 0);
                StatusText.Text = "Работает";
                simulationWorker.RunWorkerAsync();
            }
        }

        private void StopSimulation_Click(object sender, RoutedEventArgs e)
        {
            if (simulationWorker.IsBusy)
            {
                simulationWorker.CancelAsync();
                StatusText.Text = "Остановка...";
            }
        }

        private void SimulationWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            BackgroundWorker worker = sender as BackgroundWorker;
            Random random = new Random();
            int customerId = 1;

            while (currentTime.Hour < 21 && !worker.CancellationPending)
            {
                if (currentTime.Hour == 12 && currentTime.Minute == 0 && !isLunchBreak)
                {
                    isLunchBreak = true;
                    worker.ReportProgress(0, new SimulationUpdate
                    {
                        Message = "Обеденный перерыв (12:00-13:00). Покупки невозможны.",
                        IsLunchBreak = true
                    });

                    while (currentTime.Hour < 13 && !worker.CancellationPending)
                    {
                        Thread.Sleep(500);
                        currentTime = currentTime.AddMinutes(1);
                        worker.ReportProgress(0, new SimulationUpdate { Time = currentTime, IsLunchBreak = true });
                    }

                    isLunchBreak = false;
                    worker.ReportProgress(0, new SimulationUpdate
                    {
                        Message = "Обеденный перерыв закончен",
                        IsLunchBreak = false
                    });
                    continue;
                }

                if (currentTime.Hour == 20 && currentTime.Minute >= 45)
                {
                    if (currentTime.Hour == 20 && currentTime.Minute == 45)
                    {
                        worker.ReportProgress(0, new SimulationUpdate
                        {
                            Message = "Магазин больше не принимает покупателей (до закрытия 15 минут)"
                        });
                    }
                }
                else if (!isLunchBreak)
                {
                    if (random.Next(0, 4) > 0) // 75% вероятность
                    {
                        bool isPriority = (customerId % 10 == 0);
                        Customer customer = new Customer(customerId++, isPriority);

                        if (random.Next(0, 3) > 0) // 2/3 покупателей в отдел 1
                        {
                            store.EnqueueCustomerToDept1(customer);
                            worker.ReportProgress(0, new SimulationUpdate
                            {
                                Message = $"Покупатель {customer.Id} {(customer.IsPriority ? "(приоритетный) " : "")}встал в очередь 1-го отдела"
                            });
                        }
                        else // 1/3 покупателей во 2 отдел
                        {
                            store.EnqueueCustomerToDept2(customer);
                            worker.ReportProgress(0, new SimulationUpdate
                            {
                                Message = $"Покупатель {customer.Id} {(customer.IsPriority ? "(приоритетный) " : "")}встал в очередь 2-го отдела"
                            });
                        }
                    }
                }

                if (!isLunchBreak)
                {
                    store.ProcessQueues(worker);
                }

                Thread.Sleep(500);
                currentTime = currentTime.AddMinutes(1);

                worker.ReportProgress(0, new SimulationUpdate
                {
                    Time = currentTime,
                    Dept1Queue = new List<Customer>(store.GetDept1Queue()),
                    Dept2Queue = new List<Customer>(store.GetDept2Queue()),
                    Dept1Served = store.Dept1ServedCount,
                    Dept2Served = store.Dept2ServedCount,
                    WarehouseCount = store.WarehouseCount,
                    IsLunchBreak = isLunchBreak
                });

                if (currentTime.Hour == 21 && currentTime.Minute == 0)
                {
                    worker.ReportProgress(0, new SimulationUpdate
                    {
                        Message = "Магазин закрывается. Обслуживаем оставшихся покупателей..."
                    });

                    while ((store.GetDept1QueueCount() > 0 || store.GetDept2QueueCount() > 0)
                        && !worker.CancellationPending)
                    {
                        store.ProcessQueues(worker);

                        worker.ReportProgress(0, new SimulationUpdate
                        {
                            Dept1Queue = new List<Customer>(store.GetDept1Queue()),
                            Dept2Queue = new List<Customer>(store.GetDept2Queue()),
                            Dept1Served = store.Dept1ServedCount,
                            Dept2Served = store.Dept2ServedCount,
                            WarehouseCount = store.WarehouseCount
                        });

                        Thread.Sleep(500);
                    }

                    worker.ReportProgress(0, new SimulationUpdate
                    {
                        Message = "Магазин закрыт. Все покупатели обслужены.",
                        Dept1Queue = new List<Customer>(),
                        Dept2Queue = new List<Customer>(),
                        WarehouseCount = store.WarehouseCount
                    });
                    break;
                }
            }
        }

        private void SimulationWorker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            var update = e.UserState as SimulationUpdate;

            if (update != null)
            {
                if (!string.IsNullOrEmpty(update.Message))
                {
                    LogMessage(update.Message);
                }

                if (update.Time != default)
                {
                    TimeText.Text = update.Time.ToString("HH:mm");
                    TimeText.Foreground = (update.Time.Hour == 12 || (update.Time.Hour == 13 && update.Time.Minute == 0))
                        ? Brushes.Red
                        : Brushes.Black;
                }

                if (update.IsLunchBreak)
                {
                    this.Background = Brushes.LightGray;
                    var lunchText = this.FindName("LunchBreakText") as TextBlock;
                    if (lunchText != null) lunchText.Visibility = Visibility.Visible;
                }
                else
                {
                    this.Background = Brushes.White;
                    var lunchText = this.FindName("LunchBreakText") as TextBlock;
                    if (lunchText != null) lunchText.Visibility = Visibility.Collapsed;
                }

                if (update.Dept1Queue != null)
                {
                    Dept1QueueList.ItemsSource = update.Dept1Queue;
                    Dept1QueueCount.Text = update.Dept1Queue.Count.ToString();
                }

                if (update.Dept2Queue != null)
                {
                    Dept2QueueList.ItemsSource = update.Dept2Queue;
                    Dept2QueueCount.Text = update.Dept2Queue.Count.ToString();
                }

                if (update.Dept1Served >= 0)
                {
                    Dept1ServedCount.Text = update.Dept1Served.ToString();
                }

                if (update.Dept2Served >= 0)
                {
                    Dept2ServedCount.Text = update.Dept2Served.ToString();
                }

                if (update.WarehouseCount >= 0)
                {
                    WarehouseCountText.Text = $"Товаров на складе: {update.WarehouseCount}";
                }
            }
        }

        private void SimulationWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            StatusText.Text = "Завершено";

            if (e.Error != null)
            {
                LogMessage($"Ошибка в симуляции: {e.Error.Message}");
            }
            else if (e.Cancelled)
            {
                LogMessage("Симуляция остановлена пользователем");
            }
            else
            {
                LogMessage("Симуляция завершена успешно");
            }
        }

        private void LogMessage(string message)
        {
            string logEntry = $"[{DateTime.Now:HH:mm:ss}] {message}";

            Dispatcher.Invoke(() =>
            {
                LogTextBox.AppendText(logEntry + Environment.NewLine);
                LogTextBox.ScrollToEnd();
            });

            try
            {
                lock (fileLock)
                {
                    File.AppendAllText(logFilePath, logEntry + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    LogTextBox.AppendText($"Ошибка записи в лог: {ex.Message}" + Environment.NewLine);
                });
            }
        }
    }

    public class SimulationUpdate
    {
        public string Message { get; set; }
        public DateTime Time { get; set; }
        public List<Customer> Dept1Queue { get; set; }
        public List<Customer> Dept2Queue { get; set; }
        public int Dept1Served { get; set; } = -1;
        public int Dept2Served { get; set; } = -1;
        public int WarehouseCount { get; set; } = -1;
        public bool IsLunchBreak { get; set; }
    }
}