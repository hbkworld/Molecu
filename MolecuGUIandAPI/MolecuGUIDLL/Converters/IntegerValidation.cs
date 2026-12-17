using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace MolekuGUIDLL.Converters
{
    public class IntegerRangeValidationRule : ValidationRule
    {
        public int Min { get; set; }
        public int Max { get; set; }

        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            if (int.TryParse(value?.ToString(), out int enteredValue))
            {
                if (enteredValue < Min || enteredValue > Max)
                {
                    return new ValidationResult(false, $"Value must be between {Min} and {Max}.");
                }
                return ValidationResult.ValidResult;
            }
            return new ValidationResult(false, "Invalid input.");
        }
    }
}
