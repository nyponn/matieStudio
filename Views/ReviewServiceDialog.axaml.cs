using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using ekz.ViewModels;

namespace ekz.Views;

public partial class ReviewServiceDialog : Window
{
    private readonly MainWindowViewModel viewModel;
    private readonly ServiceViewModel service;

    public ReviewServiceDialog(MainWindowViewModel vm, ServiceViewModel svc)
    {
        InitializeComponent();
        viewModel = vm;
        service = svc;
        serviceTitleBlock.Text = svc.Name;
        var masters = vm.mastersLinkedToService(svc.Id).ToList();
        masterCombo.ItemsSource = masters;
        if (masters.Count > 0)
        {
            masterCombo.SelectedIndex = 0;
        }

        if (masters.Count == 0)
        {
            aboutMasterRadio.IsEnabled = false;
            aboutServiceRadio.IsChecked = true;
        }

        aboutMasterRadio.IsCheckedChanged += (_, _) => updateMasterEnabled();
        aboutServiceRadio.IsCheckedChanged += (_, _) => updateMasterEnabled();
        ratingSlider.ValueChanged += (_, _) =>
        {
            ratingLabel.Text = ((int)Math.Round(ratingSlider.Value)).ToString();
        };

        updateMasterEnabled();

        cancelButton.Click += (_, _) => Close(false);
        okButton.Click += onOkClick;
    }

#pragma warning disable CS8618
    public ReviewServiceDialog()
    {
        InitializeComponent();
    }
#pragma warning restore CS8618

    private void updateMasterEnabled()
    {
        var masterMode = aboutMasterRadio.IsChecked == true;
        masterCombo.IsEnabled = masterMode && masterCombo.Items.Count > 0;
    }

    private void onOkClick(object? sender, RoutedEventArgs e)
    {
        var aboutMaster = aboutMasterRadio.IsChecked == true;
        MasterViewModel? master = null;
        if (aboutMaster)
        {
            master = masterCombo.SelectedItem as MasterViewModel;
            if (master is null && masterCombo.Items.Count > 0)
            {
                return;
            }
        }

        var rating = (int)Math.Clamp(Math.Round(ratingSlider.Value), 1, 5);
        var text = commentBox.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(text))
        {
            viewModel.StatusText = "Введите текст отзыва";
            return;
        }

        viewModel.addReviewForService(service, master, rating, text, aboutMaster);
        Close(true);
    }
}
