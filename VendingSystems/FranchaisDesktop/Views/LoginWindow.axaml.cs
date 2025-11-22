using System;
using Avalonia.Input;
using Avalonia.ReactiveUI;
using FrabchaisDesktop.Views;
using ReactiveUI;

namespace FrabchaisDesktop.Views;

public partial class MainWindow : ReactiveWindow<LoginWindowViewModel>
{
    public MainWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables => { });
    }
    private void OnRegisterClicked(object? sender, PointerPressedEventArgs e)
    {
        Console.WriteLine("Register clicked"); 
    }

}