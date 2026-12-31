using System;
using System.IO;
using System.Threading.Tasks;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

public sealed partial class DesignToCode
{
    // Only bitmaps decoded by this component belong to it. Source, LoadFile
    // and DesignFileImporter can also supply caller-owned bitmaps.
    private Bitmap? _loadedImage;
    private int _sourceVersion;

    private async void HandleChooseFileClick()
    {
        StopAutoPlay();
        if (OnChooseFileRequested?.Invoke() == true) return;
        if (Platform.Files is not { IsSupported: true } storage)
        {
            if (EffectiveSimulation?.Source is { } sample)
            {
                UseSample();
                Announce(EffectiveLabels.AnnounceSource(sample.Name) + " " + EffectiveLabels.SimulationNote);
            }
            return;
        }

        int version = ++_sourceVersion;
        var options = new FilePickerOptions { Title = EffectiveLabels.ChooseFile };
        var filter = new FilePickerFileType(DesignToCodeFormat.TypesText(_acceptedFileTypes));
        foreach (string entry in DesignToCodeFormat.Entries(_acceptedFileTypes))
        {
            if (entry.StartsWith('.')) filter.Patterns.Add("*" + entry);
            else filter.MimeTypes.Add(entry);
        }
        if (filter.MimeTypes.Count > 0 || filter.Patterns.Count > 0) options.FileTypes.Add(filter);

        try
        {
            var files = await storage.OpenFilesAsync(options);
            if (version == _sourceVersion && files.Count > 0)
                await LoadFileAsync(files[0]);
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (version == _sourceVersion) Reject(EffectiveLabels.Unreadable);
        }
    }

    private void HandleFileDrag(DragEvent e)
    {
        if ((e.AllowedEffects & DragDropEffects.Copy) == 0 || (e.Data.Files.Count == 0 && !e.Data.IsEmpty)) return;
        e.Effect = DragDropEffects.Copy;
        SetDragging(true);
    }

    private void HandleFileDrop(DragEvent e)
    {
        SetDragging(false);
        if ((e.AllowedEffects & DragDropEffects.Copy) == 0 || e.Data.Files.Count == 0) return;
        e.Effect = DragDropEffects.Copy;
        _ = LoadFileAsync(e.Data.Files[0]);
    }

    /// <summary>Validates and decodes a chosen or dropped image. A newer selection
    /// or removal supersedes pending reads without replacing the current design.</summary>
    public async Task<bool> LoadFileAsync(StorageFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        StopAutoPlay();
        int version = ++_sourceVersion;
        Bitmap decoded;
        long actualSize;
        try
        {
            long size = await file.GetSizeAsync();
            if (version != _sourceVersion) return false;
            if (CheckFile(file.Name, size) is { } error)
            {
                Reject(error);
                return false;
            }
            using var stream = await file.OpenReadAsync();
            using var bytes = new MemoryStream();
            var buffer = new byte[64 * 1024];
            while (version == _sourceVersion)
            {
                int read = await stream.ReadAsync(buffer.AsMemory());
                if (version != _sourceVersion) return false;
                if (read == 0) break;
                // The browser and some drag sources report an unknown size.
                if (bytes.Length + read > _maxFileSize)
                {
                    Reject(EffectiveLabels.TooLarge(DesignToCodeFormat.SizeText(_maxFileSize)));
                    return false;
                }
                bytes.Write(buffer, 0, read);
            }
            if (version != _sourceVersion) return false;
            actualSize = bytes.Length;
            decoded = await Task.Run(() => ImageDecoder.Decode(bytes.ToArray(), 32_000_000));
        }
        catch (Exception)
        {
            if (version == _sourceVersion) Reject(EffectiveLabels.Unreadable);
            return false;
        }

        if (version != _sourceVersion || !LoadFile(file.Name, decoded, actualSize))
        {
            decoded.Dispose();
            return false;
        }
        _loadedImage = decoded;
        return true;
    }
}
