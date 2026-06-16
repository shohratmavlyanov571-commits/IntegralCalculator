using Microsoft.Data.Sqlite;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace IntegralCalculator.ViewModels
{
    public class CalculationViewModel : ViewModelBase
    {
        private string _lowerLimit = "0";
        private string _upperLimit = "10";
        private string _steps = "1000000";
        private string _result = "0";
        private bool _isCalculating;
        private bool _isSaved = true;
        private bool _hasCalculatedResult = false;

        public string LowerLimit
        {
            get => _lowerLimit;
            set { _lowerLimit = value; OnPropertyChanged(); }
        }

        public string UpperLimit
        {
            get => _upperLimit;
            set { _upperLimit = value; OnPropertyChanged(); }
        }

        public string Steps
        {
            get => _steps;
            set { _steps = value; OnPropertyChanged(); }
        }

        public string Result
        {
            get => _result;
            set { _result = value; OnPropertyChanged(); }
        }

        public bool IsCalculating
        {
            get => _isCalculating;
            set { _isCalculating = value; OnPropertyChanged(); }
        }

        public bool IsSaved
        {
            get => _isSaved;
            set { _isSaved = value; OnPropertyChanged(); }
        }

        public bool HasCalculatedResult
        {
            get => _hasCalculatedResult;
            set { _hasCalculatedResult = value; OnPropertyChanged(); }
        }

        public ICommand CalculateCommand { get; }
        public ICommand SaveCommand { get; }

        public CalculationViewModel()
        {
            CalculateCommand = new RelayCommand(async _ => await ExecuteCalculationAsync(), _ => !IsCalculating);
            SaveCommand = new RelayCommand(_ => ExecuteSave(), _ => !IsCalculating && HasCalculatedResult && !IsSaved);
        }

        private async Task ExecuteCalculationAsync()
        {
            // Çökmeleri önlemek için girdi doğrulamaları
            if (!double.TryParse(LowerLimit, out double a) || !double.TryParse(UpperLimit, out double b) || !int.TryParse(Steps, out int n))
            {
                MessageBox.Show("Ошибка: Некорректный ввод численных значений.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (n <= 0)
            {
                MessageBox.Show("Ошибка: Количество шагов должно быть больше 0.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            IsCalculating = true;
            try
            {
                double calculatedResult = await Task.Run(() => CalculateIntegralParallel(a, b, n));
                Result = calculatedResult.ToString("F6");
                IsSaved = false;
                HasCalculatedResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Критическая ошибка при вычислении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsCalculating = false;
            }
        }

        public bool ExecuteSave()
        {
            if (!double.TryParse(LowerLimit, out double a) || !double.TryParse(UpperLimit, out double b) || !double.TryParse(Result, out double res))
            {
                return false;
            }

            try
            {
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
                        command.Parameters.AddWithValue("@Result", res);
                        command.Parameters.AddWithValue("@CalculationDate", DateTime.Now.ToString("o"));
                        command.ExecuteNonQuery();
                    }
                }
                IsSaved = true;
                MessageBox.Show("Результаты успешно сохранены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении в БД: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private double Function(double x) => x * x;

        private double CalculateIntegralParallel(double a, double b, int n)
        {
            double h = (b - a) / n;
            double sum = 0.5 * (Function(a) + Function(b));

            int taskCount = Environment.ProcessorCount;
            int stepsPerTask = n / taskCount;
            if (stepsPerTask == 0) stepsPerTask = 1;

            int actualTaskCount = (n < taskCount) ? 1 : taskCount;
            Task<double>[] tasks = new Task<double>[actualTaskCount];

            for (int i = 0; i < actualTaskCount; i++)
            {
                int start = i * stepsPerTask + 1;
                int end = (i == actualTaskCount - 1) ? n - 1 : (i + 1) * stepsPerTask;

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