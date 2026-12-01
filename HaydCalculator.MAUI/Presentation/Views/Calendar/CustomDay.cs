using XCalendar.Core.Models;
using XCalendar.Maui.Views;

namespace HaydCalculator.Presentation.Views.Calendar;

public partial class CustomDay : CalendarDay
{
    public CustomDay()
    {
        MainStyle = CreateStyle(MainColor, MainTextColor);
    }

    // DayView takes its colors from MainStyle (bound to its Selected/CurrentMonth/OtherMonth styles),
    // so the style has to be rebuilt whenever a color changes; a Style cannot be changed once applied.
    public Color MainColor
    {
        get;
        set
        {
            if (Equals(field, value))
            {
                return;
            }

            field = value;
            OnPropertyChanged(nameof(MainColor));
            MainStyle = CreateStyle(value, MainTextColor);
        }
    } = Colors.White;

    public Color MainTextColor
    {
        get;
        set
        {
            if (Equals(field, value))
            {
                return;
            }

            field = value;
            OnPropertyChanged(nameof(MainTextColor));
            MainStyle = CreateStyle(MainColor, value);
        }
    } = Colors.Black;

    public Style MainStyle
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged(nameof(MainStyle));
        }
    }

    private static Style CreateStyle(Color backgroundColor, Color textColor)
    {
        return new Style(typeof(DayView))
        {
            Setters =
            {
                new Setter { Property = VisualElement.BackgroundColorProperty, Value = backgroundColor },
                new Setter { Property = DayView.TextColorProperty, Value = textColor },
            },
        };
    }
}
