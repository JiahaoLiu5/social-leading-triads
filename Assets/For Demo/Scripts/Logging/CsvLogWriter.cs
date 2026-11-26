using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Buffered CSV writer shared by the data loggers. It creates one time-stamped file under
/// <see cref="Application.persistentDataPath"/>, keeps it open, and flushes rows at a fixed interval.
/// After a write error it logs once and ignores further rows.
/// </summary>
public sealed class CsvLogWriter : IDisposable
{
    private readonly float flushInterval;
    private StreamWriter writer;
    private float nextFlushTime;

    /// <summary>Full path of the file.</summary>
    public string FilePath { get; }

    public CsvLogWriter(string folderName, string filePrefix, string header, float flushIntervalSeconds)
    {
        flushInterval = flushIntervalSeconds;

        string folderPath = Path.Combine(Application.persistentDataPath, folderName);
        string timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmssfff", CultureInfo.InvariantCulture);
        FilePath = Path.Combine(folderPath, $"{filePrefix}_{timestamp}.csv");

        try
        {
            Directory.CreateDirectory(folderPath);
            var stream = new FileStream(FilePath, FileMode.Create, FileAccess.Write, FileShare.Read);
            writer = new StreamWriter(stream, new UTF8Encoding(false), 1 << 16) { NewLine = "\n" };
            writer.WriteLine(header);
            writer.Flush();
            Debug.Log($"[CsvLogWriter] Writing to {FilePath}");
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    /// <summary>Appends one row. The line break is added here.</summary>
    public void WriteRow(StringBuilder row)
    {
        if (writer == null) return;
        try
        {
            writer.WriteLine(row.ToString());
            if (Time.unscaledTime < nextFlushTime) return;
            nextFlushTime = Time.unscaledTime + flushInterval;
            writer.Flush();
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    /// <summary>Writes buffered rows to disk.</summary>
    public void Flush()
    {
        if (writer == null) return;
        try
        {
            writer.Flush();
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    /// <summary>Flushes and closes the file.</summary>
    public void Dispose()
    {
        StreamWriter closing = writer;
        writer = null;
        if (closing == null) return;
        try
        {
            closing.Dispose();
        }
        catch (Exception e)
        {
            Debug.LogError($"[CsvLogWriter] Closing {FilePath} failed: {e.Message}");
        }
    }

    private void Fail(Exception e)
    {
        Debug.LogError($"[CsvLogWriter] Writing to {FilePath} failed, logging stops: {e.Message}");

        StreamWriter failed = writer;
        writer = null;
        try
        {
            failed?.Dispose();
        }
        catch (Exception)
        {
            // Closing flushes again and fails for the same reason, which has been reported above.
        }
    }
}
