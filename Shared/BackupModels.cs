using System;
using System.Collections.Generic;

namespace CredencialVirtualWeb.Shared
{
    public enum BackupRestoreMode
    {
        Merge = 0,
        Replace = 1
    }

    public class BackupMetadata
    {
        public string App { get; set; } = "credencial-virtual-web";
        public int SchemaVersion { get; set; } = 1;
        public string DatabaseUrl { get; set; } = string.Empty;
        public string ExportedAt { get; set; } = string.Empty;
        public string ExportedBy { get; set; } = string.Empty;
        public string Format { get; set; } = "credencial-v1";
        public int TotalRegistros { get; set; }
        public Dictionary<string, int> Counts { get; set; } = new Dictionary<string, int>();
    }

    public class BackupNodeSummary
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
        public bool IsObjectMap { get; set; } = true;
        public bool Selected { get; set; } = true;
    }

    public class BackupParseResult
    {
        public bool Valid { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
        public BackupMetadata Metadata { get; set; } = new BackupMetadata();
        public List<BackupNodeSummary> Nodes { get; set; } = new List<BackupNodeSummary>();
        public Dictionary<string, string> RawNodeJsonMap { get; set; } = new Dictionary<string, string>();
        public int TotalRegistros { get; set; }
    }

    public class BackupExportResult
    {
        public string FileName { get; set; } = string.Empty;
        public string JsonContent { get; set; } = string.Empty;
        public byte[] Bytes { get; set; } = Array.Empty<byte>();
        public BackupMetadata Metadata { get; set; } = new BackupMetadata();
        public List<BackupNodeSummary> Nodes { get; set; } = new List<BackupNodeSummary>();
    }

    public class BackupNodeRestoreResult
    {
        public string NodeName { get; set; } = string.Empty;
        public int Count { get; set; }
        public bool Success { get; set; }
        public string MethodUsed { get; set; } = "PATCH";
        public string Message { get; set; } = string.Empty;
    }

    public class BackupRestoreReport
    {
        public bool Success { get; set; }
        public BackupRestoreMode Mode { get; set; }
        public int TotalNodosProcesados { get; set; }
        public int TotalRegistrosRestaurados { get; set; }
        public List<BackupNodeRestoreResult> Results { get; set; } = new List<BackupNodeRestoreResult>();
    }
}
