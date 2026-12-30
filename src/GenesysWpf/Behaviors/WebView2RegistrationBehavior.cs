using System.Windows;
using System.Windows.Input;
using Microsoft.Web.WebView2.Wpf;

namespace GenesysWpf.Behaviors;

/// <summary>
/// View glue only: hands the WebView2 control to the ViewModel command once
/// the control is loaded, so no initialization logic lives in code-behind.
/// </summary>
public static class WebView2RegistrationBehavior
{
    public static readonly DependencyProperty RegisterCommandProperty =
        DependencyProperty.RegisterAttached(
            "RegisterCommand",
            typeof(ICommand),
            typeof(WebView2RegistrationBehavior),
            new PropertyMetadata(null, OnRegisterCommandChanged));

    public static ICommand? GetRegisterCommand(DependencyObject obj) =>
        (ICommand?)obj.GetValue(RegisterCommandProperty);

    public static void SetRegisterCommand(DependencyObject obj, ICommand? value) =>
        obj.SetValue(RegisterCommandProperty, value);

    private static void OnRegisterCommandChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is not WebView2 webView)
        {
            return;
        }

        webView.Loaded -= OnLoaded;
        webView.Loaded += OnLoaded;

        if (webView.IsLoaded)
        {
            Execute(webView);
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is WebView2 webView)
        {
            Execute(webView);
        }
    }

    private static void Execute(WebView2 webView)
    {
        var command = GetRegisterCommand(webView);
        if (command?.CanExecute(webView) == true)
        {
            command.Execute(webView);
        }
    }
}
