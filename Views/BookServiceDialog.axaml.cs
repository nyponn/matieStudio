using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ekz.ViewModels;

namespace ekz.Views;

public partial class BookServiceDialog : Window
{
    private readonly MainWindowViewModel viewModel;
    private readonly ServiceViewModel service;

    public BookServiceDialog(MainWindowViewModel vm, ServiceViewModel svc)
    {
        InitializeComponent();
        viewModel = vm;
        service = svc;
        serviceTitleBlock.Text = $"{svc.Name} — {svc.PriceText}";
        var masters = vm.mastersLinkedToService(svc.Id).ToList();
        masterCombo.ItemsSource = masters;
        if (masters.Count > 0)
        {
            masterCombo.SelectedIndex = 0;
        }

        if (masters.Count == 0)
        {
            hintBlock.Text = "Нет привязанных мастеров. Попросите модератора привязать услугу.";
            okButton.IsEnabled = false;
        }

        cancelButton.Click += (_, _) => Close(false);
        okButton.Click += onOkClick;
    }

    // Constructor for designer
#pragma warning disable CS8618
    public BookServiceDialog()
    {
        InitializeComponent();
    }
#pragma warning restore CS8618

    private async void onOkClick(object? sender, RoutedEventArgs e)
    {
        if (masterCombo.SelectedItem is not MasterViewModel master)
        {
            hintBlock.Text = "Выберите мастера.";
            return;
        }

        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        var time = new TimeOnly(12, 0);
        var ok = await viewModel.bookServiceAsync(service, master, date, time);
        Close(ok);
    }
}
