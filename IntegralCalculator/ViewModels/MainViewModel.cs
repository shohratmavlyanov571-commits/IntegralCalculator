using IntegralCalculator.Models;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;

namespace IntegralCalculator.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private double _lowerLimit;
        private double _upperLimit = 10;
        private int _steps = 1000000;
        private double _result;
        private bool _isCalculating;
        private ObservableCollection<CalculationRecord> _history;

        public double LowerLimit
        {
            get => _lowerLimit;
            set { _lowerLimit = value; OnPropertyChanged(); }
        }

        public double UpperLimit
        {
            get => _upperLimit;
            set { _upperLimit = value; OnPropertyChanged(); }
        }

        public int Steps
        {
            get => _steps;
            set { _steps = value; OnPropertyChanged(); }
        }

        public double Result
        {
            get => _result;
            set { _result = value; OnPropertyChanged(); }
        }

        public bool IsCalculating
        {
            get => _isCalculating;
            set { _isCalculating = value; OnPropertyChanged(); }
        }

        public ObservableCollection<CalculationRecord> History
        {
            get => _history;
            set { _history = value; OnPropertyChanged(); }
        }

        public ICommand CalculateCommand { get; }

        public MainViewModel()
        {
            CalculateCommand = new RelayCommand(async _ => await ExecuteCalculationAsync(), _ => !IsCalculating);
            LoadHistory();
        }

        private void LoadHistory()
        {
            var historyList = new List<CalculationRecord>();

            using (var connection = new SqliteConnection("Data Source=calculations.db"))
            {
                connection.Open();
                string selectQuery = "SELECT Id, LowerLimit, UpperLimit, Result, CalculationDate FROM Records ORDER BY CalculationDate DESC";

                using (var command = new SqliteCommand(selectQuery, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        historyList.Add(new CalculationRecord
                        {
                            Id = reader.GetInt32(0),
                            LowerLimit = reader.GetDouble(1),
                            UpperLimit = reader.GetDouble(2),
                            Result = reader.GetDouble(3),
                            CalculationDate = DateTime.Parse(reader.GetString(4))
                        });
                    }
                }
            }

            History = new ObservableCollection<CalculationRecord>(historyList);
        }

        private async Task ExecuteCalculationAsync()
        {
            IsCalculating = true;

            try
            {
                double a = LowerLimit;
                double b = UpperLimit;
                int n = Steps;

                Result = await Task.Run(() => CalculateIntegralParallel(a, b, n));

                using (var connection = new SqliteConnection("Data Source=calculations.db"))
                {
                    connection.Open();
                    string insertQuery = @"
                        INSERT INTO Records (LowerLimit, UpperLimit, Result, CalculationDate)
                        VALUES (@LowerLimit, @UpperLimit, @Result, @CalculationDate)";

                    using (var command = new SqliteCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@LowerLimit", a);
                        command.Parameters.AddWithValue("@UpperLimit", b);
                        command.Parameters.AddWithValue("@Result", Result);
                        command.Parameters.AddWithValue("@CalculationDate", DateTime.Now.ToString("o"));

                        command.ExecuteNonQuery();
                    }
                }

                LoadHistory();
            }
            finally
            {
                IsCalculating = false;
            }
        }

        private double Function(double x) => x * x;

        private double CalculateIntegralParallel(double a, double b, int n)
        {
            double h = (b - a) / n;
            double sum = 0.5 * (Function(a) + Function(b));

            int taskCount = Environment.ProcessorCount;
            int stepsPerTask = n / taskCount;
            Task<double>[] tasks = new Task<double>[taskCount];

            for (int i = 0; i < taskCount; i++)
            {
                int start = i * stepsPerTask + 1;
                int end = (i == taskCount - 1) ? n - 1 : (i + 1) * stepsPerTask;

                tasks[i] = Task.Run(() =>
                {
                    double localSum = 0;
                    for (int j = start; j <= end; j++)
                    {
                        localSum += Function(a + j * h);
                    }
                    return localSum;
                });
            }

            Task.WaitAll(tasks);
            foreach (var task in tasks)
            {
                sum += task.Result;
            }

            return sum * h;
        }
    }
}