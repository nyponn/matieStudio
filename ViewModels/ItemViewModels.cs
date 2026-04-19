using System;
using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using ekz.Data;
using ekz.Helpers;

namespace ekz.ViewModels;

public sealed class UserViewModel
{
    public UserViewModel(User user)
    {
        Id = user.Id;
        Email = user.Email;
        FullName = user.FullName;
        Phone = user.Phone ?? string.Empty;
        Balance = user.Balance ?? 0;
        Role = user.Role;
        PasswordHash = user.PasswordHash;
    }

    public int Id { get; }
    public string Email { get; }
    public string FullName { get; }
    public string Phone { get; }
    public decimal Balance { get; }
    public UserRole Role { get; }
    public string PasswordHash { get; }
}

public sealed class CollectionViewModel
{
    public CollectionViewModel(Collection collection)
    {
        Id = collection.Id;
        Name = collection.Name;
        Description = collection.Description ?? string.Empty;
    }

    public int Id { get; }
    public string Name { get; }
    public string Description { get; }
}

public sealed class ServiceViewModel : ViewModelBase
{
    private bool isVisible = true;

    public ServiceViewModel(Service service, CollectionViewModel? collection, string mastersSummary)
    {
        Id = service.Id;
        Name = service.Name;
        Description = service.Description ?? string.Empty;
        Price = service.Price;
        DurationMinutes = service.DurationMinutes;
        CollectionId = service.CollectionId;
        CollectionName = collection?.Name ?? "Без коллекции";
        IsCustomCosplay = service.IsCustomCosplay == true;
        IsHolidayRelated = service.IsHolidayRelated == true;
        UpdatedAt = service.UpdatedAt ?? service.CreatedAt ?? DateTime.Now;
        MastersSummaryText = mastersSummary;

        Bitmap? bitmap = null;
        var path = ServicePhotoPaths.tryResolveForService(service);
        if (path != null)
        {
            try
            {
                bitmap = new Bitmap(path);
            }
            catch
            {
                bitmap = null;
            }
        }

        previewImage = bitmap;
        hasPhoto = bitmap != null;
    }

    private readonly Bitmap? previewImage;
    private readonly bool hasPhoto;

    public int Id { get; }
    public string Name { get; }
    public string Description { get; }
    public decimal Price { get; }
    public int DurationMinutes { get; }
    public int? CollectionId { get; }
    public string CollectionName { get; }
    public bool IsCustomCosplay { get; }
    public bool IsHolidayRelated { get; }
    public DateTime UpdatedAt { get; }
    public string MastersSummaryText { get; }
    public Bitmap? PreviewImage => previewImage;
    public bool HasPhoto => hasPhoto;

    public string PriceText => $"{Price:0.00} ₽";
    public string DurationText => $"{DurationMinutes} мин.";
    public string UpdatedText => $"Изменено: {UpdatedAt:dd.MM.yyyy HH:mm}";

    public bool IsVisible
    {
        get => isVisible;
        set
        {
            isVisible = value;
            OnPropertyChanged();
        }
    }
}

public sealed class MasterViewModel
{
    public MasterViewModel(Master master, UserViewModel? userView)
    {
        Id = master.Id;
        User = userView;
        QualificationLevel = master.QualificationLevel ?? 1;
        PromotionRequested = master.PromotionRequested == true;
        PromotionRequestedAt = master.PromotionRequestedAt;
    }

    public int Id { get; }
    public UserViewModel? User { get; }
    public int QualificationLevel { get; }
    public bool PromotionRequested { get; }
    public DateTime? PromotionRequestedAt { get; }

    public string DisplayName => User?.FullName ?? $"Мастер #{Id}";

    public ObservableCollection<ServiceViewModel> Services { get; set; } = new();
}

public sealed class AppointmentViewModel
{
    public AppointmentViewModel(
        Appointment appointment,
        UserViewModel? client,
        ServiceViewModel? service,
        string masterDisplayName)
    {
        Id = appointment.Id;
        ClientName = client?.FullName ?? "Неизвестно";
        ServiceName = service?.Name ?? "Неизвестно";
        MasterId = appointment.MasterId;
        MasterName = masterDisplayName;
        AppointmentDate = appointment.AppointmentDate;
        AppointmentTime = appointment.AppointmentTime;
        QueueNumber = appointment.QueueNumber ?? 0;
        Status = appointment.Status ?? "scheduled";
    }

    public int Id { get; }
    public string ClientName { get; }
    public string ServiceName { get; }
    public int MasterId { get; }
    public string MasterName { get; }
    public DateOnly AppointmentDate { get; }
    public TimeOnly AppointmentTime { get; }
    public int QueueNumber { get; }
    public string Status { get; }

    public string SlotDisplayText => $"{AppointmentDate:dd.MM.yyyy} {AppointmentTime:hh\\:mm}";

    public string QueueDisplayText => QueueNumber > 0 ? $"Очередь: {QueueNumber}" : "Очередь: не назначена";
}

public sealed class ReviewViewModel
{
    public ReviewViewModel(Review review, UserViewModel? client, ServiceViewModel? service, string? masterName)
    {
        Id = review.Id;
        ClientName = client?.FullName ?? "Неизвестно";
        ServiceName = service?.Name ?? "Без услуги";
        MasterName = string.IsNullOrWhiteSpace(masterName) ? "Без мастера" : masterName;
        Rating = review.Rating ?? 0;
        Comment = review.Comment ?? string.Empty;
        ReviewType = review.ReviewType ?? string.Empty;
        CreatedAt = review.CreatedAt ?? DateTime.Now;
    }

    public int Id { get; }
    public string ClientName { get; }
    public string ServiceName { get; }
    public string MasterName { get; }
    public int Rating { get; }
    public string Comment { get; }
    public string ReviewType { get; }
    public DateTime CreatedAt { get; }
}

public sealed class BalanceTransactionViewModel
{
    public BalanceTransactionViewModel(BalanceTransaction transaction, UserViewModel? user)
    {
        Id = transaction.Id;
        UserName = user?.FullName ?? "Неизвестно";
        Amount = transaction.Amount;
        PaymentMethod = transaction.PaymentMethod ?? "card";
        TransactionDate = transaction.TransactionDate ?? DateTime.Now;
    }

    public int Id { get; }
    public string UserName { get; }
    public decimal Amount { get; }
    public string PaymentMethod { get; }
    public DateTime TransactionDate { get; }
}
