namespace Kestrel.Services;

using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Windows;
using Kestrel.Core.Models;

/// <summary>
/// Manages application settings with JSON persistence to %AppData%\Kestrel\settings.json.
/// </summary>
public class SettingsService
{
    private const string SettingsFileName = "settings.json";
    private const string SettingsDirectory = "Kestrel";

    private readonly string _settingsPath;
    private readonly JsonSerializerOptions _serializerOptions;

    private AppSettings _settings = AppSettings.CreateDefault();

    /// <summary>
    /// Event raised when settings are updated or reset.
    /// </summary>
    public event EventHandler? SettingsChanged;

    /// <summary>
    /// Gets the current settings instance.
    /// </summary>
    public AppSettings Settings => _settings;

    /// <summary>
    /// Gets the path to the settings file.
    /// </summary>
    public string SettingsPath => _settingsPath;

    /// <summary>
    /// Initialize the settings service and load persisted settings.
    /// Creates default settings if none exist.
    /// </summary>
    public SettingsService()
    {
        _serializerOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase),
                new FontWeightJsonConverter()
            }
        };

        string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _settingsPath = Path.Combine(appDataPath, SettingsDirectory, SettingsFileName);

        LoadSettings();
    }

    /// <summary>
    /// Load settings from JSON file or create defaults if not found.
    /// </summary>
    private void LoadSettings()
    {
        if (File.Exists(_settingsPath))
        {
            try
            {
                string json = File.ReadAllText(_settingsPath);
                _settings = JsonSerializer.Deserialize<AppSettings>(json, _serializerOptions) ?? AppSettings.CreateDefault();
            }
            catch (Exception ex)
            {
                // Log error and fallback to defaults
                Trace.WriteLine($"Failed to load settings: {ex.Message}");
                _settings = AppSettings.CreateDefault();
            }
        }
        else
        {
            _settings = AppSettings.CreateDefault();
            SaveSettings();
        }
    }

    /// <summary>
    /// Save current settings to JSON file.
    /// </summary>
    public void SaveSettings()
    {
        try
        {
            string? directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(_settings, _serializerOptions);
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"Failed to save settings: {ex.Message}");
        }
    }

    /// <summary>
    /// Reset all settings to factory defaults and save.
    /// </summary>
    public void ResetToDefaults()
    {
        _settings.ResetToDefaults();
        SaveSettings();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Update a specific setting property and save.
    /// </summary>
    /// <typeparam name="T">Property type.</typeparam>
    /// <param name="propertyExpression">Lambda expression for the property.</param>
    /// <param name="newValue">New value to set.</param>
    public void UpdateProperty<T>(Expression<Func<AppSettings, T>> propertyExpression, T newValue)
    {
        if (propertyExpression.Body is not MemberExpression member || member.Member is not PropertyInfo propInfo)
            return;

        var currentValue = propInfo.GetValue(_settings);
        if (!Equals(currentValue, newValue))
        {
            propInfo.SetValue(_settings, newValue);
            SaveSettings();
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Update multiple properties at once (batch update).
    /// </summary>
    /// <param name="updateAction">Action to modify settings.</param>
    public void UpdateProperties(Action<AppSettings> updateAction)
    {
        updateAction(_settings);
        SaveSettings();
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Get the current value of a property.
    /// </summary>
    /// <param name="propertyExpression">Lambda expression for the property.</param>
    /// <returns>The current property value.</returns>
    public T GetPropertyValue<T>(Func<AppSettings, T> propertyExpression)
    {
        return propertyExpression(_settings);
    }

    private sealed class FontWeightJsonConverter : JsonConverter<FontWeight>
    {
        public override FontWeight Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int weight))
            {
                return FontWeight.FromOpenTypeWeight(Math.Clamp(weight, 1, 999));
            }

            if (reader.TokenType == JsonTokenType.String)
            {
                string? name = reader.GetString();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    var converter = new FontWeightConverter();
                    if (converter.ConvertFromInvariantString(name) is FontWeight parsed)
                    {
                        return parsed;
                    }
                }
            }
            else if (reader.TokenType == JsonTokenType.StartObject)
            {
                reader.Skip();
            }

            return FontWeights.SemiBold;
        }

        public override void Write(Utf8JsonWriter writer, FontWeight value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(value.ToOpenTypeWeight());
        }
    }
}
