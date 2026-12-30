using System.ComponentModel;

namespace EventBooking.Mobile.Helpers;

/// <summary>
/// The message under each form field, keyed by the field's property name, as on Create Account.
/// Pages bind to it with <c>{Binding Errors[Email]}</c> (Controls/FieldError). A field's message goes away as soon
/// as that field is edited; <see cref="Link"/> adds more properties that clear it (a date and its time).
/// </summary>
public sealed class FormErrors : INotifyPropertyChanged
{
    private readonly List<KeyValuePair<string, string>> _errors = []; // in the order the form checks them
    private readonly Dictionary<string, string[]> _clearedBy = [];

    public FormErrors(INotifyPropertyChanged owner) =>
        owner.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is not { } changed) return;
            Clear(changed);
            foreach (var (field, properties) in _clearedBy)
                if (properties.Contains(changed)) Clear(field);
        };

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The message for a field, or null.</summary>
    public string? this[string field] => _errors.FirstOrDefault(e => e.Key == field).Value;

    public bool HasAny => _errors.Count > 0;

    /// <summary>The first message in form order, or null when every field is fine.</summary>
    public string? First => _errors.Count == 0 ? null : _errors[0].Value;

    /// <summary>Sets (or with null clears) a field's message.</summary>
    public void Set(string field, string? message)
    {
        var had = _errors.RemoveAll(e => e.Key == field) > 0;
        if (message is not null) _errors.Add(new(field, message));
        if (had || message is not null) Changed(field);
    }

    public void Clear(string field) => Set(field, null);

    public void ClearAll()
    {
        foreach (var field in _errors.Select(e => e.Key).ToList()) Clear(field);
    }

    /// <summary>Also clears <paramref name="field"/>'s message when one of <paramref name="properties"/> changes.</summary>
    public void Link(string field, params string[] properties) => _clearedBy[field] = properties;

    private void Changed(string field)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs($"Item[{field}]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasAny)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(First)));
    }
}
