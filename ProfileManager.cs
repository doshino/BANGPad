using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
namespace StickLab;
public sealed class ProfileManager
{
    public sealed record Store(Guid Active, List<GameProfile> Profiles, List<Guid>? Favorites = null);
    readonly string folder;
    string FilePath => Path.Combine(folder, "profiles.json");
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    public Store Data { get; private set; }
    public GameProfile Active => Data.Profiles.First(p => p.Id == Data.Active);
    public ProfileManager(string? deviceFolder = null, Store? seed = null)
    {
        folder = deviceFolder ?? AppStorage.Folder;
        if (deviceFolder == null) AppStorage.Migrate("profiles.json");
        if (File.Exists(FilePath))
        {
            Data = JsonSerializer.Deserialize<Store>(File.ReadAllText(FilePath)) ?? throw new IOException("Empty profile store.");
            Validate(Data);
            return;
        }
        if (seed != null) { Data = seed; Commit(seed); return; }
        var t = new Tuning(Shape: "Disabled");
        var p = new GameProfile(Guid.NewGuid(), "Default", t, t);
        var list = new List<GameProfile> { p };
        foreach (var path in (AppStorage.IsPortable ? Array.Empty<string>() : new[] { Path.GetFullPath("profile.json"), Path.Combine(AppContext.BaseDirectory, "profile.json") }.Distinct(StringComparer.OrdinalIgnoreCase)))
        {
            if (!File.Exists(path)) continue;
            var old = JsonSerializer.Deserialize<Tuning[]>(File.ReadAllText(path));
            if (old?.Length != 2) throw new IOException("Invalid legacy profile.");
            p = new GameProfile(Guid.NewGuid(), "Imported legacy", old[0], old[1]);
            list.Add(p); break;
        }
        Data = new Store(p.Id, list); Commit(Data);
    }
    static void Check(Tuning t)
    {
        if (t == null || t.Shape is not ("Disabled" or "Circular" or "Quadrada" or "Cruz" or "X") || t.OuterShape is not ("Default" or "Circular" or "Square" or "Custom")) throw new IOException("Invalid shape.");
        foreach (double v in new[] {t.Center,t.Up,t.Down,t.Left,t.Right,t.Outer})
            if (!double.IsFinite(v) || v < 0 || v > .95) throw new IOException("Invalid deadzone value.");
        foreach (double v in new[] { t.SensitivityX, t.SensitivityY })
            if (!double.IsFinite(v) || v < 0 || v > 2) throw new IOException("Invalid axis sensitivity.");
        if (!double.IsFinite(t.Smoothing) || t.Smoothing < 0 || t.Smoothing > 100) throw new IOException("Invalid smoothing strength.");
        if (!double.IsFinite(t.Rotation) || t.Rotation < -180 || t.Rotation > 180 || t.Rotation != Math.Round(t.Rotation)) throw new IOException("Invalid stick rotation.");
        if (!double.IsFinite(t.Curve) || t.Curve < .2 || t.Curve > 3) throw new IOException("Invalid curve.");
    }
    static void Validate(Store s)
    {
        if (s.Profiles == null || s.Profiles.Count == 0 || s.Profiles.Any(p => p == null) || !s.Profiles.Any(p => p.Id == s.Active) || s.Profiles.Select(p=>p.Id).Distinct().Count()!=s.Profiles.Count || s.Profiles.Select(p=>p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=s.Profiles.Count) throw new IOException("Invalid profile store.");
        foreach(var p in s.Profiles) { if(string.IsNullOrWhiteSpace(p.Name) || p.Name.Length>80 || p.Id==Guid.Empty) throw new IOException("Invalid profile name or ID."); SavedBind.ValidateLibrary(p.Binds); if(p.Motors is {} m && m != m.Normalize()) throw new IOException("Invalid vibration tuning."); Check(p.Left); Check(p.Right); if (!p.LeftTrigger.Valid || !p.RightTrigger.Valid) throw new IOException("Invalid trigger tuning."); }
    }
    void Commit(Store s)
    {
        Validate(s); Directory.CreateDirectory(folder);
        string temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(s, Options));
        File.Move(temp, FilePath, true); Data = s;
    }
    public bool IsFavorite(Guid id) => Data.Favorites?.Contains(id)==true;
    public void ToggleFavorite(Guid id) { var list=(Data.Favorites??new List<Guid>()).ToList(); if(!list.Remove(id))list.Add(id); Commit(Data with {Favorites=list}); }
    public void Activate(Guid id) => Commit(Data with { Active = id });
    public void Save(StickPair pair) => Replace(Active with { Left=pair.Left, Right=pair.Right, LeftTrigger=pair.LeftTrigger, RightTrigger=pair.RightTrigger, Mapping=pair.Mapping, Motors=pair.Motors });
    void Replace(GameProfile p) => Commit(Data with { Profiles=Data.Profiles.Select(x=>x.Id==p.Id?p:x).ToList() });
    public void Rename(GameProfile p,string name) => Replace(p with {Name=name.Trim()});
    public void SaveBinds(SavedBind[] binds) => Replace(Active with { Binds = SavedBind.CopyLibrary(binds) });
    public void Add(string name, StickPair pair, SavedBind[]? binds = null) => Commit(Data with {Profiles=Data.Profiles.Append(new GameProfile(Guid.NewGuid(),name.Trim(),pair.Left,pair.Right,pair.LeftTrigger,pair.RightTrigger,pair.Mapping,SavedBind.CopyLibrary(binds),pair.Motors)).ToList()});
    public void Delete(GameProfile p)
    {
        if(p.Id==Data.Active) throw new InvalidOperationException("Activate another profile first.");
        Commit(Data with {Profiles=Data.Profiles.Where(x=>x.Id!=p.Id).ToList(), Favorites=Data.Favorites?.Where(x=>x!=p.Id).ToList()});
    }
    public void Import(string path)
    {
        var p=JsonSerializer.Deserialize<GameProfile>(File.ReadAllText(path)) ?? throw new IOException("Invalid profile.");
        Add(p.Name,p.Pair,p.Binds);
    }
    public void Export(GameProfile p,string path) => File.WriteAllText(path,JsonSerializer.Serialize(p,Options));
}