using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SoftPhone;

public partial class NewProfileDialog : Window
{
    public NewProfileDialog()
    {
        InitializeComponent();
    }

    private void Ok_OnClick(object? sender, RoutedEventArgs e)
    {
        var name = ProfileNameTextBox.Text?.Trim();
        var valid = !string.IsNullOrWhiteSpace(name) &&
                    name is not ("." or "..") &&
                    name!.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        Close(valid ? name : null);
    }

    private void Cancel_OnClick(object? sender, RoutedEventArgs e)
    {
        Close(null);
    }
}
