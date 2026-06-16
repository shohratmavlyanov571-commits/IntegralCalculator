using System;

namespace IntegralCalculator.Models
{
    public class CalculationRecord
    {
        public int Id { get; set; }
        public double LowerLimit { get; set; }
        public double UpperLimit { get; set; }
        public double Result { get; set; }
        public DateTime CalculationDate { get; set; }
    }
}