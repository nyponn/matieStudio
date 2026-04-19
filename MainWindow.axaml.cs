using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using ekz.Data;
using ekz.Helpers;
using ekz.ViewModels;
using ekz.Views;

namespace ekz;

public partial class MainWindow : Window
{
    private readonly AppDbContext dbContext = new();
    private bool shutdownConfirmed;

    public MainWindow()
    {
        InitializeComponent();
        DatabaseSeeder.Seed(dbContext);
        DataContext = new MainWindowViewModel(dbContext);

        Closing += onClosingAsync;

        if (this.FindControl<Button>("MinimizeButton") is Button minimizeButton)
        {
            minimizeButton.Click += (_, _) => WindowState = WindowState.Minimized;
        }

        if (this.FindControl<Button>("CloseButton") is Button closeButton)
        {
            closeButton.Click += (_, _) => Close();
        }

        if (this.FindControl<Grid>("TitleBarGrid") is Grid titleBar)
        {
            titleBar.PointerPressed += onTitlePointerPressed;
        }

        tryLoadLogo();
    }

    private void tryLoadLogo()
    {
        var path = AppResourcePaths.tryResolveLogoPath();
        if (path is null || !File.Exists(path))
        {
            return;
        }

        if (this.FindControl<Image>("logoImage") is not { } img ||
            this.FindControl<TextBlock>("logoPlaceholder") is not { } placeholder)
        {
            return;
        }

        try
        {
            img.Source = new Bitmap(path);
            img.IsVisible = true;
            placeholder.IsVisible = false;
        }
        catch
        {
            img.IsVisible = false;
            placeholder.IsVisible = true;
        }
    }

    private void onTitlePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginMoveDrag(e);
        }
    }

    private async void onClosingAsync(object? sender, WindowClosingEventArgs e)
    {
        if (shutdownConfirmed)
        {
            return;
        }

        e.Cancel = true;
        if (await confirmCloseAsync())
        {
            shutdownConfirmed = true;
            Close();
        }
    }

    private async Task<bool> confirmCloseAsync()
    {
        var dialog = new Window
        {
            Title = "Подтверждение",
            Width = 400,
            Height = 170,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Content = new StackPanel
            {
                Margin = new Avalonia.Thickness(16),
                Spacing = 14,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Вы действительно хотите закрыть приложение?",
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap
                    },
                    new StackPanel
                    {
                        Orientation = Avalonia.Layout.Orientation.Horizontal,
                        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                        Spacing = 10,
                        Children =
                        {
                            new Button { Content = "Отмена", Width = 100 },
                            new Button { Content = "Закрыть", Width = 100 }
                        }
                    }
                }
            }
        };

        var root = (StackPanel)dialog.Content!;
        var buttonsPanel = (StackPanel)root.Children[1];
        var cancelButton = (Button)buttonsPanel.Children[0];
        var closeConfirmButton = (Button)buttonsPanel.Children[1];

        cancelButton.Click += (_, _) => dialog.Close(false);
        closeConfirmButton.Click += (_, _) => dialog.Close(true);

        return await dialog.ShowDialog<bool>(this);
    }

    private async void OnBookClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.DataContext is not ServiceViewModel service)
        {
            return;
        }

        if (DataContext is not MainWindowViewModel vm)
        {
            return;
        }

        if (vm.CurrentUser is null)
        {
            vm.StatusText = "Войдите как клиент, чтобы записаться на услугу.";
            vm.showLogin();
            return;
        }

        if (vm.CurrentUser.Role != UserRole.Client)
        {
            vm.StatusText = "Запись доступна только клиентам.";
            return;
        }

        var dlg = new BookServiceDialog(vm, service);
        await dlg.ShowDialog<bool>(this);
    }

    private async void OnReviewClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.DataContext is not ServiceViewModel service)
        {
            return;
        }

        if (DataContext is not MainWindowViewModel vm)
        {
            return;
        }

        if (vm.CurrentUser is null)
        {
            vm.StatusText = "Войдите, чтобы оставить отзыв.";
            vm.showLogin();
            return;
        }

        var dlg = new ReviewServiceDialog(vm, service);
        await dlg.ShowDialog<bool>(this);
    }

}
