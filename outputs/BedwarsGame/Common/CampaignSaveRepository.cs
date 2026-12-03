using System;
using System.IO;
using System.Text.Json;

namespace BedwarsGame;

public enum CampaignSaveLoadStatus
{
    Loaded,
    NotFound,
    Corrupted
}

public sealed record CampaignSaveLoadResult(
    CampaignSaveLoadStatus Status,
    CampaignProgress Progress,
    string FilePath,
    string? ErrorMessage = null);

public interface ICampaignSaveRepository
{
    string GetSavePath(RaidFaction faction);
    CampaignSaveLoadResult Load(RaidFaction faction);
    bool TrySave(RaidFaction faction, CampaignProgress progress, out string? errorMessage);
    bool TryReset(RaidFaction faction, out CampaignProgress freshProgress, out string? errorMessage);
}

public sealed class JsonCampaignSaveRepository : ICampaignSaveRepository
{
    private const string LegacySaveFileName = "campaign_save.json";
    private const string LegacyProgressFileName = "campaign_progress.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private static readonly RaidFaction[] KnownFactions =
    {
        RaidFaction.Auditors,
        RaidFaction.FurryGuard,
        RaidFaction.Scavengers
    };

    public static string DefaultRootDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NextGenBedwars");

    public string RootDirectory { get; }

    public JsonCampaignSaveRepository()
        : this(DefaultRootDirectory)
    {
    }

    public JsonCampaignSaveRepository(string rootDirectory)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            throw new ArgumentException("存档根目录不能为空。", nameof(rootDirectory));
        }

        RootDirectory = rootDirectory;
    }

    public string GetSavePath(RaidFaction faction)
    {
        string fileName = faction switch
        {
            RaidFaction.Auditors => "campaign_auditors.json",
            RaidFaction.FurryGuard => "campaign_furry_guard.json",
            RaidFaction.Scavengers => "campaign_scavengers.json",
            RaidFaction.None => LegacySaveFileName,
            _ => $"campaign_{faction.ToString().ToLowerInvariant()}.json"
        };
        return Path.Combine(RootDirectory, fileName);
    }

    public CampaignSaveLoadResult Load(RaidFaction faction)
    {
        string primaryPath = GetSavePath(faction);
        string? sourcePath = ResolveReadPath(faction, primaryPath);
        if (sourcePath is null)
        {
            return new CampaignSaveLoadResult(
                CampaignSaveLoadStatus.NotFound,
                new CampaignProgress(),
                primaryPath,
                null);
        }

        try
        {
            string json = File.ReadAllText(sourcePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new CampaignSaveLoadResult(
                    CampaignSaveLoadStatus.Corrupted,
                    new CampaignProgress(),
                    sourcePath,
                    "战役存档文件为空，已保留原文件以防数据丢失。");
            }

            CampaignSaveData? data = JsonSerializer.Deserialize<CampaignSaveData>(json, JsonOptions);
            if (data is null)
            {
                return new CampaignSaveLoadResult(
                    CampaignSaveLoadStatus.Corrupted,
                    new CampaignProgress(),
                    sourcePath,
                    "战役存档内容无效（反序列化为空），已保留原文件以防数据丢失。");
            }

            CampaignProgress progress = CampaignProgress.FromSaveData(data);
            return new CampaignSaveLoadResult(
                CampaignSaveLoadStatus.Loaded,
                progress,
                sourcePath,
                null);
        }
        catch (InvalidDataException ex)
        {
            return new CampaignSaveLoadResult(
                CampaignSaveLoadStatus.Corrupted,
                new CampaignProgress(),
                sourcePath,
                ex.Message);
        }
        catch (JsonException ex)
        {
            return new CampaignSaveLoadResult(
                CampaignSaveLoadStatus.Corrupted,
                new CampaignProgress(),
                sourcePath,
                $"战役存档 JSON 格式损坏，无法解析（{ex.Message}），已保留原文件。");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new CampaignSaveLoadResult(
                CampaignSaveLoadStatus.Corrupted,
                new CampaignProgress(),
                sourcePath,
                $"读取战役存档失败：{ex.Message}");
        }
    }

    public bool TrySave(RaidFaction faction, CampaignProgress progress, out string? errorMessage)
    {
        ArgumentNullException.ThrowIfNull(progress);

        errorMessage = null;
        string path = GetSavePath(faction);
        string tmpPath = path + ".tmp";

        try
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(progress.CreateSaveData(), JsonOptions);
            File.WriteAllText(tmpPath, json);
            File.Move(tmpPath, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            TryDeleteTempFile(tmpPath);
            errorMessage = $"保存战役存档失败：{ex.Message}";
            return false;
        }
    }

    public bool TryReset(RaidFaction faction, out CampaignProgress freshProgress, out string? errorMessage)
    {
        freshProgress = new CampaignProgress();
        errorMessage = null;

        string path = GetSavePath(faction);
        if (File.Exists(path))
        {
            TryBackupCorruptedFile(path);
        }

        return TrySave(faction, freshProgress, out errorMessage);
    }

    private string? ResolveReadPath(RaidFaction faction, string primaryPath)
    {
        if (File.Exists(primaryPath))
        {
            return primaryPath;
        }

        if (faction == RaidFaction.FurryGuard)
        {
            string altFurryGuardPath = Path.Combine(RootDirectory, "campaign_furryguard.json");
            if (File.Exists(altFurryGuardPath))
            {
                return altFurryGuardPath;
            }
        }

        if (faction == RaidFaction.Scavengers && !HasAnyFactionSave())
        {
            string legacySavePath = Path.Combine(RootDirectory, LegacySaveFileName);
            if (File.Exists(legacySavePath))
            {
                return legacySavePath;
            }

            string legacyProgressPath = Path.Combine(RootDirectory, LegacyProgressFileName);
            if (File.Exists(legacyProgressPath))
            {
                return legacyProgressPath;
            }
        }

        return null;
    }

    private bool HasAnyFactionSave()
    {
        foreach (RaidFaction knownFaction in KnownFactions)
        {
            if (File.Exists(GetSavePath(knownFaction)))
            {
                return true;
            }
        }

        return File.Exists(Path.Combine(RootDirectory, "campaign_furryguard.json"));
    }

    private static void TryBackupCorruptedFile(string sourcePath)
    {
        try
        {
            string timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
            string backupPath = $"{sourcePath}.corrupted.{timestamp}.bak";
            File.Copy(sourcePath, backupPath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best-effort backup; do not block user-confirmed reset.
        }
    }

    private static void TryDeleteTempFile(string tmpPath)
    {
        try
        {
            if (File.Exists(tmpPath))
            {
                File.Delete(tmpPath);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Ignore cleanup failure.
        }
    }
}
