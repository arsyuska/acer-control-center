using AcerControlCenter.App.ViewModels;

namespace AcerControlCenter.App.Services;

/// <summary>All UI text in one table. XAML binds with {Binding [Key], Source={x:Static s:Localizer.Instance}}.</summary>
public sealed class Localizer : ObservableObject
{
    public static Localizer Instance { get; } = new();

    private static readonly Dictionary<string, (string Uk, string En)> Table = new()
    {
        ["Overview"] = ("Огляд", "Overview"),
        ["Control"] = ("Керування", "Control"),
        ["Device"] = ("Пристрій", "Device"),
        ["Cpu"] = ("Процесор", "CPU"),
        ["Gpu"] = ("Відеокарта", "GPU"),
        ["Fans"] = ("Вентилятори", "Fans"),
        ["Battery"] = ("Батарея", "Battery"),
        ["Temperature"] = ("Температура", "Temperature"),
        ["Memory"] = ("Пам’ять", "Memory"),
        ["Load"] = ("Навантаження", "Load"),
        ["Charging"] = ("Заряджається", "Charging"),
        ["PluggedIn"] = ("Від мережі", "Plugged in"),
        ["OnBattery"] = ("Від батареї", "On battery"),
        ["Paused"] = ("Пауза на батареї", "Paused on battery"),
        ["NoSense"] = ("NitroSense не відповідає", "NitroSense not responding"),
        ["PowerMode"] = ("Режим живлення", "Power mode"),
        ["Efficiency"] = ("Тихий", "Quiet"),
        ["Balanced"] = ("Баланс", "Balanced"),
        ["Performance"] = ("Максимум", "Performance"),
        ["RefreshRate"] = ("Частота екрана", "Refresh rate"),
        ["Brightness"] = ("Яскравість", "Brightness"),
        ["KeepRate"] = ("Залишити {0} Hz?", "Keep {0} Hz?"),
        ["RevertIn"] = ("Повернення через {0} с", "Reverting in {0} s"),
        ["Keep"] = ("Залишити", "Keep"),
        ["Revert"] = ("Повернути", "Revert"),
        ["ApplyFailed"] = ("Windows відхилила зміну", "Windows rejected the change"),
        ["NoControls"] = ("Немає доступних налаштувань", "No controls available"),
        ["Model"] = ("Модель", "Model"),
        ["Graphics"] = ("Графіка", "Graphics"),
        ["Board"] = ("Плата", "Board"),
        ["System"] = ("Система", "System"),
        ["Sources"] = ("Джерела даних", "Data sources"),
        ["Online"] = ("Підключено", "Connected"),
        ["Unavailable"] = ("Недоступно", "Unavailable"),
        ["Theme"] = ("Тема", "Theme"),
        ["Language"] = ("Мова", "Language"),
        ["Minimize"] = ("Згорнути", "Minimize"),
        ["Maximize"] = ("Розгорнути", "Maximize"),
        ["Close"] = ("Закрити", "Close"),
    };

    private string _language = "uk";

    public string Language
    {
        get => _language;
        set
        {
            if (!Set(ref _language, value == "uk" ? "uk" : "en")) return;
            Raise("Item[]");
            Raise(nameof(NextLanguage));
        }
    }

    /// <summary>Label of the language switch: the language you would change to.</summary>
    public string NextLanguage => Language == "uk" ? "EN" : "UA";

    public string this[string key] =>
        Table.TryGetValue(key, out var text) ? (Language == "uk" ? text.Uk : text.En) : key;
}
