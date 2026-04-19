using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using ekz.Data;
using ekz.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ekz.ViewModels;

public enum MainArea
{
    Catalog,
    Login,
    Register,
    ClientCabinet,
    ModeratorCabinet,
    AdminCabinet,
    MasterCabinet
}

public sealed class MainWindowViewModel : ViewModelBase
{
    private const int defaultPageSize = 3;

    private readonly AppDbContext context;
    private readonly ObservableCollection<UserViewModel> users = new();
    private readonly ObservableCollection<ServiceViewModel> services = new();
    private readonly ObservableCollection<ServiceViewModel> visibleServices = new();
    private readonly ObservableCollection<CollectionViewModel> collections = new();
    private readonly ObservableCollection<MasterViewModel> masters = new();
    private readonly ObservableCollection<AppointmentViewModel> appointments = new();
    private readonly ObservableCollection<AppointmentViewModel> myAppointments = new();
    private readonly ObservableCollection<AppointmentViewModel> masterSchedule = new();
    private readonly ObservableCollection<ReviewViewModel> reviews = new();
    private readonly ObservableCollection<BalanceTransactionViewModel> transactions = new();

    private string? searchText;
    private string selectedCollectionFilter = allCollectionsLabel;
    private bool isCustomTab = true;
    private int currentPage = 1;
    private int pageSize = defaultPageSize;
    private int totalFilteredCount;
    private MainArea area = MainArea.Catalog;

    private string? loginEmail;
    private string? loginPassword;
    private string? registerName;
    private string? registerEmail;
    private string? registerPhone;
    private string? registerPassword;
    private decimal topUpAmount = 1000;
    private decimal reviewRating = 5;
    private string? reviewComment;
    private string? statusText = "Готово";

    private UserViewModel? currentUser;
    private UserViewModel? selectedUser;
    private ServiceViewModel? selectedService;
    private MasterViewModel? selectedMaster;

    private string adminEditFullName = string.Empty;
    private UserRole adminEditRole = UserRole.Client;
    private decimal adminEditBalance;
    private bool adminEditorActive;

    private string serviceEditName = string.Empty;
    private string serviceEditDescription = string.Empty;
    private decimal serviceEditPrice;
    private int serviceEditDurationMinutes = 60;
    private CollectionViewModel? serviceEditCollection;
    private bool serviceEditIsCustomCosplay = true;
    private bool serviceEditIsHolidayRelated;

    public MainWindowViewModel(AppDbContext db)
    {
        context = db;

        showCatalogCommand = new RelayCommand(_ => showCatalog());
        showLoginCommand = new RelayCommand(_ => showLogin(), _ => true);
        showRegisterCommand = new RelayCommand(_ => showRegister());
        logoutCommand = new RelayCommand(_ => logout());
        openCabinetCommand = new RelayCommand(_ => openCabinet());

        loginCommand = new RelayCommand(_ => login());
        registerCommand = new RelayCommand(_ => register());

        topUpCommand = new RelayCommand(_ => topUpBalance());
        addReviewCommand = new RelayCommand(_ => addReview());

        addServiceCommand = new RelayCommand(_ => addService(), _ => isModeratorOrAdmin());
        selectServiceCommand = new RelayCommand(
            p => {
                if (p is ServiceViewModel s)
                {
                    SelectedService = s;
                }
            },
            _ => isModeratorOrAdmin());

        saveServiceEditsCommand = new RelayCommand(_ => saveServiceEdits(), _ => isModeratorOrAdmin() && selectedService is not null);

        bindServiceCommand = new RelayCommand(
            _ => bindServiceToMaster(),
            _ => isModeratorOrAdmin() && selectedService is not null && selectedMaster is not null);

        unbindServiceCommand = new RelayCommand(
            _ => unbindServiceFromMaster(),
            _ => isModeratorOrAdmin() && selectedService is not null && selectedMaster is not null);
        promoteMasterCommand = new RelayCommand(
            p => {
                if (p is MasterViewModel m)
                {
                    SelectedMaster = m;
                }

                promoteSelectedMaster();
            },
            _ => isModeratorOrAdmin());

        deleteUserCommand = new RelayCommand(
            p => {
                if (p is UserViewModel u)
                {
                    SelectedUser = u;
                }

                deleteSelectedUser();
            },
            _ => currentUser?.Role == UserRole.Admin &&
                 selectedUser is not null &&
                 selectedUser.Id != currentUser!.Id);

        addEmployeeCommand = new RelayCommand(_ => addEmployee(), _ => currentUser?.Role == UserRole.Admin);

        saveAdminUserCommand = new RelayCommand(
            _ => saveAdminUserEdits(),
            _ => currentUser?.Role == UserRole.Admin && selectedUser is not null);

        requestPromotionCommand = new RelayCommand(_ => requestPromotion(), _ => currentUser?.Role == UserRole.Master);

        prevPageCommand = new RelayCommand(_ => goPrevPage());
        nextPageCommand = new RelayCommand(_ => goNextPage());

        loadData();
    }

    private const string allCollectionsLabel = "Все";

    public static UserRole[] AllRoles => Enum.GetValues<UserRole>();

    public MainArea Area
    {
        get => area;
        set
        {
            area = value;
            OnPropertyChanged();
            notifyAreaFlags();
        }
    }

    public ObservableCollection<UserViewModel> Users => users;
    public ObservableCollection<ServiceViewModel> Services => services;
    public ObservableCollection<ServiceViewModel> VisibleServices => visibleServices;
    public ObservableCollection<CollectionViewModel> Collections => collections;
    public ObservableCollection<MasterViewModel> Masters => masters;
    public ObservableCollection<AppointmentViewModel> Appointments => appointments;
    public ObservableCollection<AppointmentViewModel> MyAppointments => myAppointments;
    public ObservableCollection<AppointmentViewModel> MasterSchedule => masterSchedule;
    public ObservableCollection<ReviewViewModel> Reviews => reviews;
    public ObservableCollection<BalanceTransactionViewModel> Transactions => transactions;

    public IReadOnlyList<string> CollectionFilterOptions
    {
        get
        {
            var list = new List<string> { allCollectionsLabel };
            list.AddRange(collections.Select(c => c.Name));
            return list;
        }
    }

    public string? SearchText
    {
        get => searchText;
        set
        {
            searchText = value;
            OnPropertyChanged();
            currentPage = 1;
            rebuildFilters();
        }
    }

    public string SelectedCollectionFilter
    {
        get => selectedCollectionFilter;
        set
        {
            selectedCollectionFilter = value ?? allCollectionsLabel;
            OnPropertyChanged();
            currentPage = 1;
            rebuildFilters();
        }
    }

    public bool IsCustomTabChecked
    {
        get => isCustomTab;
        set
        {
            isCustomTab = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCosplayTabChecked));
            currentPage = 1;
            rebuildFilters();
        }
    }

    public bool IsCosplayTabChecked
    {
        get => !isCustomTab;
        set
        {
            isCustomTab = !value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsCustomTabChecked));
            currentPage = 1;
            rebuildFilters();
        }
    }

    public string PaginationText
    {
        get
        {
            if (totalFilteredCount == 0)
            {
                return $"0 из {totalFilteredCount}";
            }

            var start = (currentPage - 1) * pageSize + 1;
            var end = Math.Min(currentPage * pageSize, totalFilteredCount);
            return $"{start}-{end} из {totalFilteredCount}";
        }
    }

    public string? StatusText
    {
        get => statusText;
        set
        {
            statusText = value;
            OnPropertyChanged();
        }
    }

    public UserViewModel? CurrentUser
    {
        get => currentUser;
        set
        {
            currentUser = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsAuthenticated));
            OnPropertyChanged(nameof(CurrentUserName));
            OnPropertyChanged(nameof(CurrentBalanceText));
            OnPropertyChanged(nameof(IsClient));
            OnPropertyChanged(nameof(IsModerator));
            OnPropertyChanged(nameof(IsAdmin));
            OnPropertyChanged(nameof(IsMaster));
            OnPropertyChanged(nameof(CanOpenCabinet));
            OnPropertyChanged(nameof(SidebarSecondaryLabel));
            OnPropertyChanged(nameof(ShowGuestLogin));
            refreshCommandStates();
        }
    }

    public UserViewModel? SelectedUser
    {
        get => selectedUser;
        set
        {
            selectedUser = value;
            OnPropertyChanged();
            syncAdminEditorFromSelection();
            refreshCommandStates();
        }
    }

    public ServiceViewModel? SelectedService
    {
        get => selectedService;
        set
        {
            selectedService = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ServiceEditorActive));
            syncServiceEditorFromSelection();
            refreshCommandStates();
        }
    }

    public MasterViewModel? SelectedMaster
    {
        get => selectedMaster;
        set
        {
            selectedMaster = value;
            OnPropertyChanged();
            refreshCommandStates();
        }
    }

    public string? LoginEmail
    {
        get => loginEmail;
        set
        {
            loginEmail = value;
            OnPropertyChanged();
        }
    }

    public string? LoginPassword
    {
        get => loginPassword;
        set
        {
            loginPassword = value;
            OnPropertyChanged();
        }
    }

    public string? RegisterName
    {
        get => registerName;
        set
        {
            registerName = value;
            OnPropertyChanged();
        }
    }

    public string? RegisterEmail
    {
        get => registerEmail;
        set
        {
            registerEmail = value;
            OnPropertyChanged();
        }
    }

    public string? RegisterPhone
    {
        get => registerPhone;
        set
        {
            registerPhone = value;
            OnPropertyChanged();
        }
    }

    public string? RegisterPassword
    {
        get => registerPassword;
        set
        {
            registerPassword = value;
            OnPropertyChanged();
        }
    }

    public decimal TopUpAmount
    {
        get => topUpAmount;
        set
        {
            topUpAmount = value;
            OnPropertyChanged();
        }
    }

    public decimal ReviewRating
    {
        get => reviewRating;
        set
        {
            reviewRating = value;
            OnPropertyChanged();
        }
    }

    public string? ReviewComment
    {
        get => reviewComment;
        set
        {
            reviewComment = value;
            OnPropertyChanged();
        }
    }

    public string AdminEditFullName
    {
        get => adminEditFullName;
        set
        {
            adminEditFullName = value;
            OnPropertyChanged();
        }
    }

    public UserRole AdminEditRole
    {
        get => adminEditRole;
        set
        {
            adminEditRole = value;
            OnPropertyChanged();
        }
    }

    public decimal AdminEditBalance
    {
        get => adminEditBalance;
        set
        {
            adminEditBalance = value;
            OnPropertyChanged();
        }
    }

    public bool AdminEditorActive
    {
        get => adminEditorActive;
        set
        {
            adminEditorActive = value;
            OnPropertyChanged();
        }
    }

    public bool ServiceEditorActive => selectedService is not null;

    public string ServiceEditName
    {
        get => serviceEditName;
        set
        {
            serviceEditName = value;
            OnPropertyChanged();
        }
    }

    public string ServiceEditDescription
    {
        get => serviceEditDescription;
        set
        {
            serviceEditDescription = value;
            OnPropertyChanged();
        }
    }

    public decimal ServiceEditPrice
    {
        get => serviceEditPrice;
        set
        {
            serviceEditPrice = value;
            OnPropertyChanged();
        }
    }

    public int ServiceEditDurationMinutes
    {
        get => serviceEditDurationMinutes;
        set
        {
            serviceEditDurationMinutes = value;
            OnPropertyChanged();
        }
    }

    public CollectionViewModel? ServiceEditCollection
    {
        get => serviceEditCollection;
        set
        {
            serviceEditCollection = value;
            OnPropertyChanged();
        }
    }

    public bool ServiceEditIsCustomCosplay
    {
        get => serviceEditIsCustomCosplay;
        set
        {
            serviceEditIsCustomCosplay = value;
            OnPropertyChanged();
        }
    }

    public bool ServiceEditIsHolidayRelated
    {
        get => serviceEditIsHolidayRelated;
        set
        {
            serviceEditIsHolidayRelated = value;
            OnPropertyChanged();
        }
    }

    public bool IsAuthenticated => CurrentUser is not null;
    public bool ShowGuestLogin => !IsAuthenticated;
    public string SidebarSecondaryLabel => IsAuthenticated ? "Выход" : "Вход";

    public bool IsCatalogArea => Area == MainArea.Catalog;
    public bool IsLoginArea => Area == MainArea.Login;
    public bool IsRegisterArea => Area == MainArea.Register;
    public bool IsClientCabinet => Area == MainArea.ClientCabinet;
    public bool IsModeratorCabinet => Area == MainArea.ModeratorCabinet;
    public bool IsAdminCabinet => Area == MainArea.AdminCabinet;
    public bool IsMasterCabinet => Area == MainArea.MasterCabinet;

    public bool IsClient => CurrentUser?.Role == UserRole.Client;
    public bool IsModerator => CurrentUser?.Role == UserRole.Moderator;
    public bool IsAdmin => CurrentUser?.Role == UserRole.Admin;
    public bool IsMaster => CurrentUser?.Role == UserRole.Master;

    public bool CanOpenCabinet => IsAuthenticated;

    public string CurrentUserName => CurrentUser?.FullName ?? "Гость";
    public string CurrentBalanceText => CurrentUser is null ? "Баланс: 0 ₽" : $"Баланс: {CurrentUser.Balance:0.00} ₽";

    private readonly RelayCommand showCatalogCommand;
    private readonly RelayCommand showLoginCommand;
    private readonly RelayCommand showRegisterCommand;
    private readonly RelayCommand logoutCommand;
    private readonly RelayCommand openCabinetCommand;
    private readonly RelayCommand loginCommand;
    private readonly RelayCommand registerCommand;
    private readonly RelayCommand topUpCommand;
    private readonly RelayCommand addReviewCommand;
    private readonly RelayCommand addServiceCommand;
    private readonly RelayCommand selectServiceCommand;
    private readonly RelayCommand saveServiceEditsCommand;
    private readonly RelayCommand bindServiceCommand;
    private readonly RelayCommand unbindServiceCommand;
    private readonly RelayCommand promoteMasterCommand;
    private readonly RelayCommand deleteUserCommand;
    private readonly RelayCommand addEmployeeCommand;
    private readonly RelayCommand saveAdminUserCommand;
    private readonly RelayCommand requestPromotionCommand;
    private readonly RelayCommand prevPageCommand;
    private readonly RelayCommand nextPageCommand;

    public ICommand ShowCatalogCommand => showCatalogCommand;
    public ICommand ShowLoginCommand => showLoginCommand;
    public ICommand ShowRegisterCommand => showRegisterCommand;
    public ICommand LogoutCommand => logoutCommand;
    public ICommand OpenCabinetCommand => openCabinetCommand;
    public ICommand LoginCommand => loginCommand;
    public ICommand RegisterCommand => registerCommand;
    public ICommand TopUpCommand => topUpCommand;
    public ICommand AddReviewCommand => addReviewCommand;
    public ICommand AddServiceCommand => addServiceCommand;
    public ICommand SelectServiceCommand => selectServiceCommand;
    public ICommand SaveServiceEditsCommand => saveServiceEditsCommand;
    public ICommand BindServiceCommand => bindServiceCommand;
    public ICommand UnbindServiceCommand => unbindServiceCommand;
    public ICommand PromoteMasterCommand => promoteMasterCommand;
    public ICommand DeleteUserCommand => deleteUserCommand;
    public ICommand AddEmployeeCommand => addEmployeeCommand;
    public ICommand SaveAdminUserCommand => saveAdminUserCommand;
    public ICommand RequestPromotionCommand => requestPromotionCommand;
    public ICommand PrevPageCommand => prevPageCommand;
    public ICommand NextPageCommand => nextPageCommand;

    public void showCatalog()
    {
        Area = MainArea.Catalog;
        StatusText = "Каталог услуг";
    }

    public void showLogin()
    {
        Area = MainArea.Login;
        StatusText = "Вход в систему";
    }

    public void showRegister()
    {
        Area = MainArea.Register;
        StatusText = "Регистрация";
    }

    public void openCabinet()
    {
        if (CurrentUser is null)
        {
            showLogin();
            return;
        }

        Area = CurrentUser.Role switch
        {
            UserRole.Client => MainArea.ClientCabinet,
            UserRole.Moderator => MainArea.ModeratorCabinet,
            UserRole.Admin => MainArea.AdminCabinet,
            UserRole.Master => MainArea.MasterCabinet,
            _ => MainArea.Catalog
        };

        StatusText = "Личный кабинет";
    }

    public void logout()
    {
        CurrentUser = null;
        Area = MainArea.Catalog;
        StatusText = "Вы вышли из аккаунта";
    }

    private void notifyAreaFlags()
    {
        OnPropertyChanged(nameof(IsCatalogArea));
        OnPropertyChanged(nameof(IsLoginArea));
        OnPropertyChanged(nameof(IsRegisterArea));
        OnPropertyChanged(nameof(IsClientCabinet));
        OnPropertyChanged(nameof(IsModeratorCabinet));
        OnPropertyChanged(nameof(IsAdminCabinet));
        OnPropertyChanged(nameof(IsMasterCabinet));
    }

    private bool isModeratorOrAdmin() =>
        CurrentUser?.Role is UserRole.Moderator or UserRole.Admin;

    public void login()
    {
        var email = LoginEmail?.Trim().ToLowerInvariant();
        var hash = PasswordHasher.hash(LoginPassword ?? string.Empty);
        var user = users.FirstOrDefault(u =>
            string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase) &&
            u.PasswordHash == hash);

        if (user is null)
        {
            StatusText = "Неверный email или пароль";
            return;
        }

        CurrentUser = user;
        showCatalog();
        StatusText = $"Добро пожаловать, {user.FullName}";
    }

    public void register()
    {
        if (string.IsNullOrWhiteSpace(RegisterName) ||
            string.IsNullOrWhiteSpace(RegisterEmail) ||
            string.IsNullOrWhiteSpace(RegisterPassword))
        {
            StatusText = "Заполните имя, email и пароль";
            return;
        }

        if (users.Any(u => string.Equals(u.Email, RegisterEmail.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            StatusText = "Пользователь с таким email уже существует";
            return;
        }

        var user = new User
        {
            FullName = RegisterName.Trim(),
            Email = RegisterEmail.Trim(),
            Phone = RegisterPhone?.Trim(),
            PasswordHash = PasswordHasher.hash(RegisterPassword),
            Role = UserRole.Client,
            Balance = 0,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        context.Users.Add(user);
        context.SaveChanges();
        var newUserId = user.Id;
        loadData();
        CurrentUser = users.FirstOrDefault(u => u.Id == newUserId);
        showCatalog();
        StatusText = "Регистрация завершена";
    }

    public void topUpBalance()
    {
        if (CurrentUser is null)
        {
            StatusText = "Сначала выполните вход";
            return;
        }

        if (TopUpAmount <= 0)
        {
            StatusText = "Введите корректную сумму";
            return;
        }

        var userEntity = context.Users.First(u => u.Id == CurrentUser.Id);
        userEntity.Balance = (userEntity.Balance ?? 0) + TopUpAmount;
        userEntity.UpdatedAt = DateTime.Now;
        context.BalanceTransactions.Add(new BalanceTransaction
        {
            UserId = userEntity.Id,
            Amount = TopUpAmount,
            PaymentMethod = "card",
            TransactionDate = DateTime.Now
        });
        context.SaveChanges();
        loadData();
        StatusText = $"Баланс пополнен на {TopUpAmount:0.00} ₽ (карта)";
    }

    public async Task<bool> bookServiceAsync(ServiceViewModel service, MasterViewModel master, DateOnly date, TimeOnly time)
    {
        _ = date;
        _ = time;

        if (CurrentUser is null)
        {
            StatusText = "Войдите, чтобы записаться";
            return false;
        }

        if (CurrentUser.Role != UserRole.Client)
        {
            StatusText = "Запись доступна для роли клиента";
            return false;
        }

        var price = service.Price;
        var client = await context.Users.FirstAsync(u => u.Id == CurrentUser.Id);
        if ((client.Balance ?? 0) < price)
        {
            StatusText = $"Недостаточно средств. Нужно {price:0.00} ₽";
            return false;
        }

        var (slotDate, slotTime) = await resolveNextFreeSlotAsync(master.Id);

        var maxQueueForDay = await context.Appointments
            .Where(a => a.MasterId == master.Id && a.AppointmentDate == slotDate)
            .MaxAsync(a => (int?)a.QueueNumber);

        var nextQueueNumber = (maxQueueForDay ?? 0) + 1;

        client.Balance = (client.Balance ?? 0) - price;
        client.UpdatedAt = DateTime.Now;

        var appointment = new Appointment
        {
            ClientId = CurrentUser.Id,
            MasterId = master.Id,
            ServiceId = service.Id,
            AppointmentDate = slotDate,
            AppointmentTime = slotTime,
            QueueNumber = nextQueueNumber,
            Status = "scheduled",
            CreatedAt = DateTime.Now
        };

        context.Appointments.Add(appointment);
        await context.SaveChangesAsync();
        await context.Entry(appointment).ReloadAsync();
        loadData();
        var q = appointment.QueueNumber ?? 0;
        StatusText = $"Запись на {slotDate:dd.MM.yyyy} {slotTime:hh\\:mm}. Номер в очереди: {q}";
        return true;
    }

    private async Task<(DateOnly date, TimeOnly time)> resolveNextFreeSlotAsync(int masterId)
    {
        for (var dayOffset = 1; dayOffset <= 14; dayOffset++)
        {
            var date = DateOnly.FromDateTime(DateTime.Today.AddDays(dayOffset));
            var used = await context.Appointments
                .Where(a => a.MasterId == masterId && a.AppointmentDate == date)
                .Select(a => a.AppointmentTime)
                .ToListAsync();

            for (var i = 0; i < 24; i++)
            {
                var candidate = new TimeOnly(9, 0).Add(TimeSpan.FromMinutes(30 * i));
                if (!used.Contains(candidate))
                {
                    return (date, candidate);
                }
            }
        }

        var fallbackDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        return (fallbackDate, new TimeOnly(18, 0));
    }

    public void addReview()
    {
        if (CurrentUser is null)
        {
            StatusText = "Войдите, чтобы оставить отзыв";
            return;
        }

        if (SelectedService is null)
        {
            StatusText = "Выберите услугу";
            return;
        }

        if (string.IsNullOrWhiteSpace(ReviewComment))
        {
            StatusText = "Введите текст отзыва";
            return;
        }

        context.Reviews.Add(new Review
        {
            ClientId = CurrentUser.Id,
            MasterId = null,
            ServiceId = SelectedService.Id,
            Rating = (int)Math.Clamp(ReviewRating, 1, 5),
            Comment = ReviewComment.Trim(),
            ReviewType = "service",
            CreatedAt = DateTime.Now
        });
        context.SaveChanges();
        loadData();
        StatusText = "Отзыв добавлен";
    }

    public void addReviewForService(ServiceViewModel service, MasterViewModel? master, int rating, string comment, bool aboutMaster)
    {
        if (CurrentUser is null)
        {
            StatusText = "Войдите, чтобы оставить отзыв";
            return;
        }

        if (string.IsNullOrWhiteSpace(comment))
        {
            StatusText = "Введите текст отзыва";
            return;
        }

        if (aboutMaster && master is null)
        {
            StatusText = "Для отзыва о мастере выберите мастера из списка";
            return;
        }

        context.Reviews.Add(new Review
        {
            ClientId = CurrentUser.Id,
            MasterId = aboutMaster ? master!.Id : null,
            ServiceId = aboutMaster ? null : service.Id,
            Rating = rating,
            Comment = comment.Trim(),
            ReviewType = aboutMaster ? "master" : "service",
            CreatedAt = DateTime.Now
        });
        context.SaveChanges();
        loadData();
        StatusText = "Отзыв отправлен";
    }

    public void addService()
    {
        if (!isModeratorOrAdmin())
        {
            StatusText = "Недостаточно прав";
            return;
        }

        var collection = collections.FirstOrDefault();
        if (collection is null)
        {
            StatusText = "Нет коллекций в базе";
            return;
        }

        var service = new Service
        {
            Name = $"Новая услуга {DateTime.Now:HHmmss}",
            Description = "Черновик услуги — отредактируйте описание",
            Price = 0,
            DurationMinutes = 60,
            CollectionId = collection.Id,
            IsCustomCosplay = true,
            IsHolidayRelated = false,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        context.Services.Add(service);
        context.SaveChanges();
        var newServiceId = service.Id;
        loadData();
        SelectedService = services.FirstOrDefault(s => s.Id == newServiceId);
        StatusText = "Услуга добавлена — заполните поля и сохраните";
    }

    public void saveServiceEdits()
    {
        if (!isModeratorOrAdmin())
        {
            StatusText = "Недостаточно прав";
            return;
        }

        if (SelectedService is null)
        {
            StatusText = "Выберите услугу в списке (кнопка «Выбрать»)";
            return;
        }

        if (string.IsNullOrWhiteSpace(serviceEditName))
        {
            StatusText = "Введите название услуги";
            return;
        }

        if (serviceEditDurationMinutes <= 0)
        {
            StatusText = "Укажите длительность больше 0 минут";
            return;
        }

        var entity = context.Services.First(s => s.Id == SelectedService.Id);
        entity.Name = serviceEditName.Trim();
        entity.Description = serviceEditDescription.Trim();
        entity.Price = serviceEditPrice;
        entity.DurationMinutes = serviceEditDurationMinutes;
        entity.CollectionId = serviceEditCollection?.Id;
        entity.IsCustomCosplay = serviceEditIsCustomCosplay;
        entity.IsHolidayRelated = serviceEditIsHolidayRelated;
        entity.UpdatedAt = DateTime.Now;
        context.SaveChanges();
        loadData();
        StatusText = "Услуга сохранена (дата и время изменения обновлены)";
    }

    public void bindServiceToMaster()
    {
        if (!isModeratorOrAdmin())
        {
            StatusText = "Недостаточно прав";
            return;
        }

        if (SelectedService is null || SelectedMaster is null)
        {
            StatusText = "Выберите услугу и мастера";
            return;
        }

        var masterEntity = context.Masters
            .Include(m => m.Services)
            .First(m => m.Id == SelectedMaster.Id);
        var serviceEntity = context.Services.First(s => s.Id == SelectedService.Id);
        if (!masterEntity.Services.Any(s => s.Id == serviceEntity.Id))
        {
            masterEntity.Services.Add(serviceEntity);
            context.SaveChanges();
        }

        loadData();
        StatusText = "Услуга привязана к мастеру";
    }

    public void unbindServiceFromMaster()
    {
        if (!isModeratorOrAdmin())
        {
            StatusText = "Недостаточно прав";
            return;
        }

        if (SelectedService is null || SelectedMaster is null)
        {
            StatusText = "Выберите услугу и мастера";
            return;
        }

        var masterEntity = context.Masters
            .Include(m => m.Services)
            .First(m => m.Id == SelectedMaster.Id);
        var serviceEntity = context.Services.First(s => s.Id == SelectedService.Id);
        if (masterEntity.Services.Remove(serviceEntity))
        {
            context.SaveChanges();
        }

        loadData();
        StatusText = "Услуга отвязана от мастера";
    }

    public void requestPromotion()
    {
        if (CurrentUser?.Role != UserRole.Master)
        {
            StatusText = "Только мастер может отправить заявку";
            return;
        }

        var master = context.Masters.FirstOrDefault(m => m.Id == CurrentUser.Id);
        if (master is null)
        {
            StatusText = "Запись мастера не найдена";
            return;
        }

        master.PromotionRequested = true;
        master.PromotionRequestedAt = DateTime.Now;
        context.SaveChanges();
        loadData();
        StatusText = "Заявка на повышение квалификации отправлена";
    }

    public void promoteSelectedMaster()
    {
        if (!isModeratorOrAdmin())
        {
            StatusText = "Недостаточно прав";
            return;
        }

        if (SelectedMaster is null)
        {
            StatusText = "Выберите мастера";
            return;
        }

        var master = context.Masters.First(m => m.Id == SelectedMaster.Id);
        var next = Math.Min(10, (master.QualificationLevel ?? 1) + 1);
        master.QualificationLevel = next;
        master.PromotionRequested = false;
        master.PromotionRequestedAt = null;
        context.SaveChanges();
        loadData();
        StatusText = "Квалификация мастера повышена";
    }

    public void deleteSelectedUser()
    {
        if (CurrentUser?.Role != UserRole.Admin)
        {
            StatusText = "Недостаточно прав";
            return;
        }

        var target = selectedUser;
        if (target is null)
        {
            StatusText = "Выберите пользователя";
            return;
        }

        if (target.Id == CurrentUser.Id)
        {
            StatusText = "Нельзя удалить собственную учётную запись";
            return;
        }

        var entity = context.Users.First(u => u.Id == target.Id);
        context.Users.Remove(entity);
        context.SaveChanges();
        loadData();
        SelectedUser = null;
        StatusText = "Пользователь удалён";
    }

    public void addEmployee()
    {
        if (CurrentUser?.Role != UserRole.Admin)
        {
            StatusText = "Недостаточно прав";
            return;
        }

        var email = $"staff_{DateTime.Now:HHmmss}@matye.local";
        var user = new User
        {
            FullName = "Новый сотрудник",
            Email = email,
            PasswordHash = PasswordHasher.hash("staff123"),
            Role = UserRole.Master,
            Balance = 0,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        context.Users.Add(user);
        context.SaveChanges();

        context.Masters.Add(new Master
        {
            Id = user.Id,
            QualificationLevel = 1,
            PromotionRequested = false
        });
        context.SaveChanges();
        loadData();
        StatusText = $"Сотрудник создан. Email: {email}, пароль: staff123";
    }

    private void syncServiceEditorFromSelection()
    {
        if (selectedService is null)
        {
            serviceEditName = string.Empty;
            serviceEditDescription = string.Empty;
            serviceEditPrice = 0;
            serviceEditDurationMinutes = 60;
            serviceEditCollection = collections.FirstOrDefault();
            serviceEditIsCustomCosplay = true;
            serviceEditIsHolidayRelated = false;
        }
        else
        {
            serviceEditName = selectedService.Name;
            serviceEditDescription = selectedService.Description;
            serviceEditPrice = selectedService.Price;
            serviceEditDurationMinutes = selectedService.DurationMinutes;
            serviceEditCollection = collections.FirstOrDefault(c => c.Id == selectedService.CollectionId)
                                    ?? collections.FirstOrDefault();
            serviceEditIsCustomCosplay = selectedService.IsCustomCosplay;
            serviceEditIsHolidayRelated = selectedService.IsHolidayRelated;
        }

        OnPropertyChanged(nameof(ServiceEditName));
        OnPropertyChanged(nameof(ServiceEditDescription));
        OnPropertyChanged(nameof(ServiceEditPrice));
        OnPropertyChanged(nameof(ServiceEditDurationMinutes));
        OnPropertyChanged(nameof(ServiceEditCollection));
        OnPropertyChanged(nameof(ServiceEditIsCustomCosplay));
        OnPropertyChanged(nameof(ServiceEditIsHolidayRelated));
    }

    private void refreshCommandStates()
    {
        selectServiceCommand.raiseCanExecuteChanged();
        saveServiceEditsCommand.raiseCanExecuteChanged();
        addServiceCommand.raiseCanExecuteChanged();
        bindServiceCommand.raiseCanExecuteChanged();
        unbindServiceCommand.raiseCanExecuteChanged();
        promoteMasterCommand.raiseCanExecuteChanged();
        deleteUserCommand.raiseCanExecuteChanged();
        addEmployeeCommand.raiseCanExecuteChanged();
        saveAdminUserCommand.raiseCanExecuteChanged();
        requestPromotionCommand.raiseCanExecuteChanged();
    }

    private void syncAdminEditorFromSelection()
    {
        if (CurrentUser?.Role != UserRole.Admin)
        {
            AdminEditorActive = false;
            return;
        }

        if (SelectedUser is null)
        {
            AdminEditorActive = false;
            return;
        }

        AdminEditFullName = SelectedUser.FullName;
        AdminEditRole = SelectedUser.Role;
        AdminEditBalance = SelectedUser.Balance;
        AdminEditorActive = true;
    }

    private void saveAdminUserEdits()
    {
        if (CurrentUser?.Role != UserRole.Admin || SelectedUser is null)
        {
            StatusText = "Выберите пользователя для сохранения";
            return;
        }

        var entity = context.Users.First(u => u.Id == SelectedUser.Id);
        entity.FullName = AdminEditFullName.Trim();
        entity.Role = AdminEditRole;
        entity.Balance = AdminEditBalance;
        entity.UpdatedAt = DateTime.Now;
        context.SaveChanges();
        loadData();
        SelectedUser = users.FirstOrDefault(u => u.Id == entity.Id);
        StatusText = "Данные пользователя сохранены";
    }

    public void loadData()
    {
        var keepUserId = selectedUser?.Id;
        var keepServiceId = selectedService?.Id;
        var keepMasterId = selectedMaster?.Id;

        users.Clear();
        services.Clear();
        visibleServices.Clear();
        collections.Clear();
        masters.Clear();
        appointments.Clear();
        myAppointments.Clear();
        masterSchedule.Clear();
        reviews.Clear();
        transactions.Clear();

        foreach (var c in context.Collections.AsNoTracking().OrderBy(x => x.Name).ToList())
        {
            collections.Add(new CollectionViewModel(c));
        }

        foreach (var u in context.Users.AsNoTracking().OrderBy(x => x.FullName).ToList())
        {
            users.Add(new UserViewModel(u));
        }

        var masterEntities = context.Masters
            .AsNoTracking()
            .Include(x => x.IdNavigation)
            .Include(x => x.Services)
            .ToList();

        var masterNamesByServiceId = buildMasterNamesByServiceId(masterEntities);

        foreach (var m in masterEntities)
        {
            var vm = new MasterViewModel(m, users.FirstOrDefault(u => u.Id == m.Id))
            {
                Services = new ObservableCollection<ServiceViewModel>(
                    m.Services.Select(s => buildServiceVm(s, masterNamesByServiceId)).ToList())
            };
            masters.Add(vm);
        }

        foreach (var s in context.Services.AsNoTracking().Include(x => x.Collection).ToList())
        {
            services.Add(buildServiceVm(s, masterNamesByServiceId));
        }

        foreach (var a in context.Appointments
                     .AsNoTracking()
                     .Include(a => a.Client)
                     .Include(a => a.Service)
                     .Include(a => a.Master).ThenInclude(m => m.IdNavigation)
                     .OrderByDescending(a => a.CreatedAt)
                     .Take(200)
                     .ToList())
        {
            var clientVm = users.FirstOrDefault(u => u.Id == a.ClientId);
            var serviceVm = services.FirstOrDefault(s => s.Id == a.ServiceId);
            var masterDisplay = a.Master.IdNavigation?.FullName ?? $"Мастер #{a.MasterId}";
            appointments.Add(new AppointmentViewModel(a, clientVm, serviceVm, masterDisplay));

            if (CurrentUser is not null && a.ClientId == CurrentUser.Id)
            {
                myAppointments.Add(new AppointmentViewModel(a, clientVm, serviceVm, masterDisplay));
            }

            if (CurrentUser is not null && CurrentUser.Role == UserRole.Master && a.MasterId == CurrentUser.Id)
            {
                masterSchedule.Add(new AppointmentViewModel(a, clientVm, serviceVm, masterDisplay));
            }
        }

        foreach (var r in context.Reviews
                     .AsNoTracking()
                     .Include(r => r.Client)
                     .Include(r => r.Service)
                     .Include(r => r.Master).ThenInclude(m => m!.IdNavigation)
                     .OrderByDescending(r => r.CreatedAt)
                     .Take(100)
                     .ToList())
        {
            var clientVm = r.ClientId is { } cid ? users.FirstOrDefault(u => u.Id == cid) : null;
            var serviceVm = r.ServiceId is { } sid ? services.FirstOrDefault(s => s.Id == sid) : null;
            var masterName = r.Master?.IdNavigation?.FullName;
            reviews.Add(new ReviewViewModel(r, clientVm, serviceVm, masterName));
        }

        foreach (var t in context.BalanceTransactions
                     .AsNoTracking()
                     .Include(t => t.User)
                     .OrderByDescending(t => t.TransactionDate)
                     .Take(100)
                     .ToList())
        {
            var uvm = users.FirstOrDefault(u => u.Id == t.UserId);
            transactions.Add(new BalanceTransactionViewModel(t, uvm));
        }

        if (CurrentUser is not null)
        {
            CurrentUser = users.FirstOrDefault(u => u.Id == CurrentUser!.Id);
        }

        SelectedUser = keepUserId is int uid ? users.FirstOrDefault(u => u.Id == uid) : null;
        SelectedService = keepServiceId is int serviceIdToRestore
            ? services.FirstOrDefault(s => s.Id == serviceIdToRestore)
            : null;
        SelectedMaster = keepMasterId is int mid ? masters.FirstOrDefault(m => m.Id == mid) : null;

        if (string.IsNullOrEmpty(selectedCollectionFilter))
        {
            selectedCollectionFilter = allCollectionsLabel;
        }

        OnPropertyChanged(nameof(CollectionFilterOptions));
        rebuildFilters();
        OnPropertyChanged(nameof(CurrentBalanceText));
        OnPropertyChanged(nameof(CurrentUserName));
        syncAdminEditorFromSelection();
        refreshCommandStates();
    }

    private static Dictionary<int, List<string>> buildMasterNamesByServiceId(IEnumerable<Master> masterEntities)
    {
        var map = new Dictionary<int, List<string>>();
        foreach (var m in masterEntities)
        {
            var name = m.IdNavigation?.FullName ?? $"Мастер #{m.Id}";
            foreach (var svc in m.Services)
            {
                if (!map.TryGetValue(svc.Id, out var list))
                {
                    list = new List<string>();
                    map[svc.Id] = list;
                }

                list.Add(name);
            }
        }

        return map;
    }

    private ServiceViewModel buildServiceVm(Service s, IReadOnlyDictionary<int, List<string>> masterNamesByServiceId)
    {
        var coll = collections.FirstOrDefault(c => c.Id == s.CollectionId);
        var masterNames = masterNamesByServiceId.TryGetValue(s.Id, out var names) ? names : [];
        var distinct = masterNames.Distinct(StringComparer.Ordinal).ToList();
        var summary = distinct.Count == 0
            ? "Мастер будет назначен администратором"
            : string.Join(", ", distinct);

        return new ServiceViewModel(s, coll, summary);
    }

    private void rebuildFilters()
    {
        var filtered = services.Where(matchesFilters).ToList();
        totalFilteredCount = filtered.Count;

        var totalPages = Math.Max(1, (int)Math.Ceiling(totalFilteredCount / (double)pageSize));
        if (currentPage > totalPages)
        {
            currentPage = totalPages;
        }

        if (totalFilteredCount == 0)
        {
            currentPage = 1;
        }

        var skip = (currentPage - 1) * pageSize;
        var page = filtered.Skip(skip).Take(pageSize).ToList();

        visibleServices.Clear();
        foreach (var vm in page)
        {
            visibleServices.Add(vm);
        }

        OnPropertyChanged(nameof(VisibleServices));
        OnPropertyChanged(nameof(PaginationText));
    }

    private bool matchesFilters(ServiceViewModel service)
    {
        if (!matchesTab(service))
        {
            return false;
        }

        if (selectedCollectionFilter != allCollectionsLabel &&
            !string.Equals(service.CollectionName, selectedCollectionFilter, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return matchesSearch(service);
    }

    private bool matchesTab(ServiceViewModel service)
    {
        // Кастом: кастомизация; Косплей: создание косплея (ветка без флага custom)
        if (isCustomTab)
        {
            return service.IsCustomCosplay;
        }

        return !service.IsCustomCosplay;
    }

    private bool matchesSearch(ServiceViewModel service)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return true;
        }

        var term = searchText.Trim().ToLowerInvariant();
        return service.Name.ToLowerInvariant().Contains(term)
               || service.Description.ToLowerInvariant().Contains(term)
               || service.CollectionName.ToLowerInvariant().Contains(term)
               || service.MastersSummaryText.ToLowerInvariant().Contains(term);
    }

    private void goPrevPage()
    {
        if (currentPage <= 1)
        {
            return;
        }

        currentPage--;
        rebuildFilters();
    }

    private void goNextPage()
    {
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalFilteredCount / (double)pageSize));
        if (currentPage >= totalPages)
        {
            return;
        }

        currentPage++;
        rebuildFilters();
    }

    public IReadOnlyList<MasterViewModel> mastersLinkedToService(int serviceId)
    {
        return masters
            .Where(m => m.Services.Any(s => s.Id == serviceId))
            .ToList();
    }
}
