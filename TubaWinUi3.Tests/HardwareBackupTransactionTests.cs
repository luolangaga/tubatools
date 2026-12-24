using Microsoft.Win32;
using TubaWinUi3.Services;
using Snapshot = TubaWinUi3.Services.HardwareSpooferService.GpuValueBackup;

namespace TubaWinUi3.Tests;

public sealed class HardwareBackupTransactionTests
{
    private const string Key = "MockOnly";
    private static readonly (string, string)[] Two = [(Key, "A"), (Key, "B")];

    private sealed class MemoryStore : IHardwareBackupStore
    {
        public string? Json;
        public bool RejectWrite;
        public bool CorruptWrite;
        public bool RejectDelete;
        public int Deletes;

        public string? Read() => Json;
        public void Write(string json)
        {
            if (RejectWrite) throw new IOException("simulated backup write failure");
            Json = CorruptWrite ? "{}" : json;
        }

        public void Delete()
        {
            if (RejectDelete) throw new IOException("simulated cleanup failure");
            Deletes++;
            Json = null;
        }
    }

    private sealed class FakeTargets
    {
        public readonly Dictionary<string, Snapshot> Values = new()
        {
            ["A"] = Text("A", "original A"),
            ["B"] = Text("B", "original B")
        };
        public string? RejectRead;
        public string? RejectRestore;
        public string? InaccurateRestore;
        public int Restores;

        public Snapshot Read(string key, string name)
        {
            if (name == RejectRead) throw new UnauthorizedAccessException("simulated snapshot read failure");
            return Values.TryGetValue(name, out var value)
                ? value : new() { KeyPath = key, ValueName = name, Exists = false };
        }

        public void Restore(Snapshot value)
        {
            Restores++;
            if (value.ValueName == RejectRestore) throw new UnauthorizedAccessException("simulated restore failure");
            if (value.ValueName != InaccurateRestore)
                Values[value.ValueName] = value;
        }
    }

    private static Snapshot Text(string name, string value) =>
        new() { KeyPath = Key, ValueName = name, Kind = RegistryValueKind.String, Value = value };
    private static HardwareBackupTransaction Tx(MemoryStore store, FakeTargets targets) =>
        new(store, targets.Read, targets.Restore);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FailedOrCorruptedBackupNeverInvokesApply(bool corrupt)
    {
        var store = new MemoryStore { CorruptWrite = corrupt, RejectWrite = !corrupt };
        var t = new FakeTargets();
        int applies = 0;
        Assert.Throws<IOException>(() => Tx(store, t).Apply(Two, () => ++applies));
        Assert.Equal(0, applies);
        Assert.Equal(0, t.Restores);
    }

    [Fact]
    public void SnapshotReadErrorNeverInvokesApply()
    {
        var store = new MemoryStore();
        var t = new FakeTargets { RejectRead = "B" };
        int applies = 0;
        Assert.Throws<UnauthorizedAccessException>(() => Tx(store, t).Apply(Two, () => ++applies));
        Assert.Equal(0, applies);
        Assert.Null(store.Json);
    }

    [Fact]
    public void ExistingOriginalsSurviveFurtherAppliesAndManualBackups()
    {
        var store = new MemoryStore();
        var targets = new FakeTargets();
        var tx = Tx(store, targets);
        tx.Apply([(Key, "A")], () => targets.Values["A"] = Text("A", "first edit"));
        tx.Prepare(Two);
        tx.Apply(Two, () => targets.Values["A"] = Text("A", "second edit"));
        var result = tx.Restore();
        Assert.Equal(2, result.VerifiedCount);
        Assert.Empty(result.Issues);
        Assert.False(result.BackupRetained);
        Assert.Equal("original A", targets.Values["A"].Value);
        Assert.Equal("original B", targets.Values["B"].Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PartialRestoreRetainsExactBackupForRetry(bool inaccurate)
    {
        var store = new MemoryStore();
        var t = new FakeTargets();
        var tx = Tx(store, t);
        tx.Prepare(Two);
        string original = store.Json!;
        t.Values["A"] = Text("A", "later A");
        t.Values["B"] = Text("B", "later B");
        if (inaccurate) t.InaccurateRestore = "B";
        else t.RejectRestore = "B";
        var partial = tx.Restore();
        Assert.Equal(1, partial.VerifiedCount);
        Assert.Single(partial.Issues);
        Assert.True(partial.BackupRetained);
        Assert.Equal(original, store.Json);
        Assert.Equal(0, store.Deletes);

        t.RejectRestore = t.InaccurateRestore = null;
        int before = t.Restores;
        var retry = tx.Restore();
        Assert.Equal(before + 1, t.Restores);
        Assert.Equal(2, retry.VerifiedCount);
        Assert.Empty(retry.Issues);
        Assert.False(retry.BackupRetained);
        Assert.Null(store.Json);
    }

    [Fact]
    public void ZeroVerifiedOrCleanupFailureDoesNotDeclareFullRestore()
    {
        var store = new MemoryStore();
        var t = new FakeTargets();
        var tx = Tx(store, t);
        tx.Prepare([(Key, "A")]);
        t.Values["A"] = Text("A", "modified");
        t.RejectRestore = "A";
        Assert.Equal(0, tx.Restore().VerifiedCount);
        Assert.NotNull(store.Json);
        t.RejectRestore = null;
        store.RejectDelete = true;
        var result = tx.Restore();
        Assert.True(result.BackupRetained);
        Assert.Single(result.Issues);
        Assert.Equal(1, result.VerifiedCount);
    }

    [Fact]
    public void ExactRestoreRetainsMissingValuesAndMultiStringBoundaries()
    {
        var store = new MemoryStore();
        var t = new FakeTargets();
        t.Values.Remove("A");
        t.Values["B"] = new() { KeyPath = Key, ValueName = "B",
            Kind = RegistryValueKind.MultiString, Values = ["one|two", "", "three"] };
        var tx = Tx(store, t);
        tx.Prepare(Two);
        t.Values["A"] = Text("A", "");
        t.Values["B"] = Text("B", "modified");
        var result = tx.Restore();
        Assert.Equal(2, result.VerifiedCount);
        Assert.False(t.Values["A"].Exists);
        Assert.Equal(new[] { "one|two", "", "three" }, t.Values["B"].Values);
    }

    [Fact]
    public void CorruptedBackupBlocksApplyAndRestoreWithoutWrites()
    {
        var store = new MemoryStore { Json = "{\"SnapshotVersion\":2,\"Values\":[{}]}" };
        var t = new FakeTargets();
        var tx = Tx(store, t);
        int applies = 0;
        Assert.ThrowsAny<Exception>(() => tx.Apply(Two, () => ++applies));
        Assert.Equal(0, applies);
        Assert.ThrowsAny<Exception>(() => tx.Restore());
        Assert.Equal(0, t.Restores);
        Assert.Equal(0, store.Deletes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OldArrayAndObjectSnapshotsCanRestoreRecordedValues(bool objectFormat)
    {
        const string entries = """
            [{"KeyPath":"MockOnly","ValueName":"A","Kind":1,"OriginalValue":"legacy value"}]
            """;
        var store = new MemoryStore { Json = objectFormat ? "{\"Entries\":" + entries + ",\"GpuValues\":[]}" : entries };
        var t = new FakeTargets();
        var tx = Tx(store, t);
        Assert.Throws<InvalidOperationException>(() => tx.Apply(Two, () => 1));
        var result = tx.Restore();
        Assert.Equal(1, result.VerifiedCount);
        Assert.Empty(result.Issues);
        Assert.Equal("legacy value", t.Values["A"].Value);
    }

    [Fact]
    public void UnrecoverableOldSyntheticValueKeepsLegacyBackup()
    {
        const string legacy = """
            {"Entries":[{"KeyPath":"__GPU__","ValueName":"DriverDesc","Kind":1,"OriginalValue":"old"},
                        {"KeyPath":"MockOnly","ValueName":"A","Kind":1,"OriginalValue":"legacy A"}],
             "GpuBackup":{"MockOnly":{"B":"legacy B"}}}
            """;
        var store = new MemoryStore { Json = legacy };
        var t = new FakeTargets();
        var result = Tx(store, t).Restore();
        Assert.Equal(2, result.VerifiedCount);
        Assert.Single(result.Issues);
        Assert.True(result.BackupRetained);
        Assert.Equal(legacy, store.Json);
        Assert.Equal("legacy B", t.Values["B"].Value);
    }

    [Fact]
    public void ExactLegacyGpuValuesCanBeRestoredWithoutInventingMissingValues()
    {
        const string legacy = """
            {"Entries":[],"GpuValues":[
            {"KeyPath":"MockOnly","ValueName":"A","Kind":7,"Values":["one|two","three"],"Exists":true},
            {"KeyPath":"MockOnly","ValueName":"B","Kind":1,"Exists":false}]}
            """;
        var store = new MemoryStore { Json = legacy };
        var t = new FakeTargets();
        var result = Tx(store, t).Restore();
        Assert.Equal(2, result.VerifiedCount);
        Assert.Empty(result.Issues);
        Assert.Null(store.Json);
        Assert.Equal(new[] { "one|two", "three" }, t.Values["A"].Values);
        Assert.False(t.Values["B"].Exists);
    }

    [Fact]
    public void FileStoreKeepsVerifiedSnapshotAndAllowsSafeRestoreOnTemporaryFiles()
    {
        var directory = Path.Combine(Path.GetTempPath(), "TubaBackupTest-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "snapshot.json");
        try
        {
            var store = new AtomicHardwareBackupStore(path);
            var t = new FakeTargets();
            var tx = new HardwareBackupTransaction(store, t.Read, t.Restore);
            tx.Prepare(Two);
            Assert.True(File.Exists(path));
            Assert.Single(Directory.GetFiles(directory));
            t.Values["A"] = Text("A", "changed");
            Assert.Equal(2, tx.Restore().VerifiedCount);
            Assert.False(File.Exists(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (Directory.Exists(directory)) Directory.Delete(directory);
        }
    }

    [Fact]
    public void MissingAndEmptySnapshotCannotReportSuccessfulRestore()
    {
        var store = new MemoryStore();
        var t = new FakeTargets();
        var tx = Tx(store, t);
        var absent = tx.Restore();
        Assert.Equal(0, absent.VerifiedCount);
        Assert.NotEmpty(absent.Issues);
        store.Json = "[]";
        var empty = tx.Restore();
        Assert.Equal(0, empty.VerifiedCount);
        Assert.True(empty.BackupRetained);
        Assert.NotEmpty(empty.Issues);
        Assert.Equal(0, store.Deletes);
    }
}
