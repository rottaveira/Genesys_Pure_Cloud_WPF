using System.Windows;
using System.Windows.Controls;

namespace GenesysWpf.Behaviors;

public static class TextBoxAutoScrollBehavior
{
    public static readonly DependencyProperty ScrollToEndOnTextChangedProperty =
        DependencyProperty.RegisterAttached(
            "ScrollToEndOnTextChanged",
            typeof(bool),
            typeof(TextBoxAutoScrollBehavior),
            new PropertyMetadata(false, OnScrollToEndChanged));

    public static bool GetScrollToEndOnTextChanged(DependencyObject obj) =>
        (bool)obj.GetValue(ScrollToEndOnTextChangedProperty);

    public static void SetScrollToEndOnTextChanged(DependencyObject obj, bool value) =>
        obj.SetValue(ScrollToEndOnTextChangedProperty, value);

    private static void OnScrollToEndChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox)
        {
            return;
        }

        textBox.TextChanged -= OnTextChanged;
        if (e.NewValue is true)
        {
            textBox.TextChanged += OnTextChanged;
        }
    }

    private static void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            textBox.ScrollToEnd();
        }
    }
}
