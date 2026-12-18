using System;
using System.IO;

[Serializable]
public sealed class ShiftSave
{
    public const int CurrentVersion = 2;
    public int Version;
    public int Day;
    public double Hour;
    public int SelectedSlot;
    public ShiftEquipmentSave Equipment;
    public ShiftBoardSave Board;
    public ShiftProgressSave Progress;

    public bool HasValidHeader => (Version == 1 || Version == CurrentVersion) && Day >= 1 && Day <= int.MaxValue / 2 - 1
        && Hour >= 0d && Hour < 24d && SelectedSlot >= 0 && SelectedSlot < ShiftEquipment.SlotCount;
}

// Erstatter bare hovedfilen etter at den nye filen er skrevet og tømt til disk.
public sealed class ShiftSaveFiles
{
    private readonly string path;
    private readonly string backup;

    public ShiftSaveFiles(string path)
    {
        this.path = path;
        backup = path + ".bak";
    }

    public bool Exists => File.Exists(path) || File.Exists(backup);

    public T Read<T>(Func<string, T> decode, out bool primaryValid) where T : class
    {
        T result = ReadFile(path, decode);
        primaryValid = result != null;
        return result ?? ReadFile(backup, decode);
    }

    private static T ReadFile<T>(string file, Func<string, T> decode) where T : class
    {
        try { return File.Exists(file) ? decode(File.ReadAllText(file)) : null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (ArgumentException) { return null; }
    }

    public void Write(string content, bool primaryValid)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            using (var writer = new StreamWriter(stream, System.Text.Encoding.UTF8, 1024, true)) writer.Write(content);
            stream.Flush(true);
        }
        if (File.Exists(path)) File.Replace(temp, path, primaryValid ? backup : null);
        else File.Move(temp, path);
    }
}
