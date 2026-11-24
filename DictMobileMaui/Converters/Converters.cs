using DictMobile.models;
using System.Globalization;

namespace IndDictionary.Converters
{
	public class BoolConverter : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			bool temp=(!(bool)value);
			return temp;
		}

		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			bool temp = (!(bool)value);
			return temp;
		}
	}
	public class CheckBoxToString : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			string temp=(bool)value? "Редактируется":"Редактировать";
			return temp;
		}

		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			bool temp = (string)value=="Редактируется"? true:false;
			return temp;
		}
	}
	public class stringToDate : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			string s = (string)value;
			if (s != null)
				return DateTime.Parse(s, new CultureInfo("ru-RU"));
			else
				return DateTime.Now;
		}

		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			return ((DateTime)value).ToString("dd.MM.yyyy");
		}
	}
	public class BoolToBorderStyle: IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			string temp = (bool)value ? "CardStyle1" : "CardStyle2";
			return App.Current.Resources[temp] as Style;
		}
		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}
	public class BoolToBorderLabelStyle : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			string temp = (bool)value ? "CardTextStyle1" : "CardTextStyle2";
			return App.Current.Resources[temp] as Style;
		}
		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}
	public class BoolToBorderText : IMultiValueConverter
	{
		public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
		{
			if ((values.Length != 2) || !(values[0] is bool isWord) || !(values[1] is dict item)) return null; else
				return isWord ? item.Word: item.Translation;
		}

		public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}

    public class ShowToWidthConverter : IValueConverter
    {
        public GridLength WhenShown { get; set; }
        public GridLength WhenHidden { get; set; }

        public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
            => (value is true) ? WhenShown : WhenHidden;

        public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
            => throw new NotSupportedException();
    }
}
