using System.Text.Json;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;

namespace RealtimeDictionary;

/// <summary>
/// The other companies the reader connected and the models added from them, kept as one setting
/// of this PC in the Notebook. Each company's key is kept apart, like Anthropic's: encrypted for
/// the Windows user, in a file of its own in the data folder (<see cref="ApiKeyStore"/>), never
/// in the Notebook and never given back.
/// </summary>
/// <remarks>
/// Read from the Notebook once and then kept here, as the other settings are. A setting the
/// app can't read (written by a later build, say) counts as none: the reader adds again.
/// </remarks>
public sealed class OtherModels
{
    private const string Setting = "other-models";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Notebook _notebook;
    private readonly string _dataFolder;
    private readonly Lock _oneAtATime = new();
    private readonly Dictionary<string, ApiKeyStore> _keys = [];
    private volatile Kept _now;

    public OtherModels(Notebook notebook, string dataFolder)
    {
        _notebook = notebook;
        _dataFolder = dataFolder;
        _now = Read(notebook.Setting(Setting));
    }

    /// <summary>The companies connected, in the order they were.</summary>
    public IReadOnlyList<OtherCompany> Companies => _now.Companies;

    /// <summary>The models added, in the order they were.</summary>
    public IReadOnlyList<AddedModel> Models => _now.Models;

    /// <summary>The models added, in the order they were, each with its company, as the Meaning Engine asks them.</summary>
    public IReadOnlyList<OtherModel> AnsweringModels
    {
        get
        {
            var now = _now;
            return [.. now.Models.Join(now.Companies, added => added.CompanyId, company => company.Id, (added, company) => new OtherModel(company, added))];
        }
    }

    /// <summary>Raised after a company or a model was added or removed, on the thread that did it.</summary>
    public event Action? Changed;

    public OtherCompany? Company(string? id) => _now.Companies.FirstOrDefault(company => company.Id == id);

    /// <summary>An added model, by what the choice of model holds for it, with its company; null when there is none.</summary>
    public OtherModel? ModelOf(string? choiceId)
    {
        var now = _now;
        return now.Models.FirstOrDefault(model => model.ChoiceId == choiceId) is { } added
               && now.Companies.FirstOrDefault(company => company.Id == added.CompanyId) is { } company
            ? new OtherModel(company, added)
            : null;
    }

    /// <summary>Where a company's key is kept; it holds none until the company is connected.</summary>
    public ApiKeyStore KeyOf(string companyId)
    {
        lock (_keys)
        {
            if (!_keys.TryGetValue(companyId, out var keys))
                _keys[companyId] = keys = ApiKeyStore.OfCompany(_dataFolder, companyId);
            return keys;
        }
    }

    /// <summary>
    /// Keeps a company whose key worked, with that key: a new one is added, one connected
    /// before gets the new key (and the name the reader gave it now). Its models stay.
    /// </summary>
    public void Keep(OtherCompany company, string key)
    {
        lock (_oneAtATime)
        {
            KeyOf(company.Id).Save(key);
            var now = _now;
            var at = now.Companies.ToList().FindIndex(kept => kept.Id == company.Id);
            Save(now with
            {
                Companies = at < 0 ? [.. now.Companies, company] : [.. now.Companies.Select((kept, i) => i == at ? company : kept)],
            });
        }
        Changed?.Invoke();
    }

    /// <summary>Adds a model of a company connected now, in place of the same model added before; false when there is no such company.</summary>
    public bool Add(AddedModel model)
    {
        lock (_oneAtATime)
        {
            var now = _now;
            if (!now.Companies.Any(company => company.Id == model.CompanyId)) return false;
            Save(now with { Models = [.. now.Models.Where(kept => kept.ChoiceId != model.ChoiceId), model] });
        }
        Changed?.Invoke();
        return true;
    }

    /// <summary>Removes an added model; false when there is none by that choice.</summary>
    public bool RemoveModel(string choiceId)
    {
        lock (_oneAtATime)
        {
            var now = _now;
            if (!now.Models.Any(model => model.ChoiceId == choiceId)) return false;
            Save(now with { Models = [.. now.Models.Where(model => model.ChoiceId != choiceId)] });
        }
        Changed?.Invoke();
        return true;
    }

    /// <summary>Removes a company with its key and every model added from it; false when there is no such company.</summary>
    public bool RemoveCompany(string companyId)
    {
        lock (_oneAtATime)
        {
            var now = _now;
            if (!now.Companies.Any(company => company.Id == companyId)) return false;
            Save(new Kept(
                [.. now.Companies.Where(company => company.Id != companyId)],
                [.. now.Models.Where(model => model.CompanyId != companyId)]));
            KeyOf(companyId).Forget();
        }
        Changed?.Invoke();
        return true;
    }

    private void Save(Kept kept)
    {
        _notebook.SaveSetting(Setting, JsonSerializer.Serialize(kept, Json));
        _now = kept;
    }

    private static Kept Read(string? saved)
    {
        try
        {
            if (saved is not null && JsonSerializer.Deserialize<Kept>(saved, Json) is { Companies: not null, Models: not null } kept)
                return kept;
        }
        catch (JsonException)
        {
            // Not one this build can read: as if nothing were added.
        }
        return new Kept([], []);
    }

    /// <summary>What the setting holds.</summary>
    private sealed record Kept(IReadOnlyList<OtherCompany> Companies, IReadOnlyList<AddedModel> Models);
}
