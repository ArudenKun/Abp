using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;

namespace Volo.Abp.EntityFramework;

internal sealed class BulkField
{
    public string Name { get; }

    public Type FieldType { get; }

    public Func<object, object?> Getter { get; }

    public BulkField(string name, Type fieldType, Func<object, object?> getter)
    {
        Name = name;
        FieldType = fieldType;
        Getter = getter;
    }
}

internal sealed class BulkEntityDataReader : IDataReader
{
    public const string InternalRowIdColumnName = "__AbpBulkRowId";

    private readonly IReadOnlyList<BulkField> _fields;
    private readonly IEnumerator<object> _enumerator;
    private readonly Action<object>? _prepareEntity;
    private readonly bool _includeRowId;
    private readonly Dictionary<string, int> _ordinals;
    private long _rowId;
    private bool _hasCurrent;
    private object? _current;
    private bool _closed;
    private bool _disposed;
    private bool _firstMoveAttempted;
    private bool _prefetched;
    private object? _prefetchedCurrent;

    public BulkEntityDataReader(
        IReadOnlyList<BulkField> fields,
        IEnumerable<object> entities,
        Action<object>? prepareEntity = null,
        bool includeRowId = false)
    {
        _fields = fields;
        _enumerator = entities.GetEnumerator();
        _prepareEntity = prepareEntity;
        _includeRowId = includeRowId;
        _ordinals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < fields.Count; i++)
        {
            _ordinals[fields[i].Name] = i;
        }

        if (includeRowId)
        {
            _ordinals[InternalRowIdColumnName] = fields.Count;
        }
    }

    public int FieldCount => _fields.Count + (_includeRowId ? 1 : 0);

    public long RowsRead => _rowId;

    public int Depth => 0;

    public bool IsClosed => _closed;

    public int RecordsAffected => -1;

    public object this[int i] => GetValue(i);

    public object this[string name] => GetValue(GetOrdinal(name));

    public bool HasAnyRows()
    {
        if (_closed)
        {
            return false;
        }

        if (_hasCurrent || _prefetched)
        {
            return true;
        }

        if (_firstMoveAttempted)
        {
            return false;
        }

        _firstMoveAttempted = true;
        if (!_enumerator.MoveNext())
        {
            return false;
        }

        _prefetched = true;
        _prefetchedCurrent = _enumerator.Current;
        return true;
    }

    public bool Read()
    {
        if (_closed)
        {
            return false;
        }

        object? current;
        if (!_firstMoveAttempted)
        {
            _firstMoveAttempted = true;
            if (!_enumerator.MoveNext())
            {
                _hasCurrent = false;
                _current = null;
                return false;
            }

            current = _enumerator.Current;
        }
        else if (_prefetched)
        {
            _prefetched = false;
            current = _prefetchedCurrent;
            _prefetchedCurrent = null;
        }
        else
        {
            if (!_enumerator.MoveNext())
            {
                _hasCurrent = false;
                _current = null;
                return false;
            }

            current = _enumerator.Current;
        }

        _current = current;
        _prepareEntity?.Invoke(_current!);
        _rowId++;
        _hasCurrent = true;
        return true;
    }

    public object GetValue(int i)
    {
        if (_includeRowId && i == _fields.Count)
        {
            return _rowId;
        }

        if (i < 0 || i >= _fields.Count)
        {
            throw new IndexOutOfRangeException($"Bulk field index {i} is out of range.");
        }

        if (!_hasCurrent)
        {
            throw new InvalidOperationException("Read must be called before accessing field values.");
        }

        var value = _fields[i].Getter(_current!);
        return value ?? DBNull.Value;
    }

    public int GetValues(object[] values)
    {
        Check.NotNull(values, nameof(values));
        var count = Math.Min(values.Length, FieldCount);
        for (var i = 0; i < count; i++)
        {
            values[i] = GetValue(i);
        }

        return count;
    }

    public string GetName(int i)
    {
        if (_includeRowId && i == _fields.Count)
        {
            return InternalRowIdColumnName;
        }

        return _fields[i].Name;
    }

    public int GetOrdinal(string name)
    {
        if (_ordinals.TryGetValue(name, out var ordinal))
        {
            return ordinal;
        }

        throw new IndexOutOfRangeException($"Bulk field '{name}' was not found.");
    }

    public Type GetFieldType(int i)
    {
        if (_includeRowId && i == _fields.Count)
        {
            return typeof(long);
        }

        return _fields[i].FieldType;
    }

    public string GetDataTypeName(int i)
    {
        return GetFieldType(i).Name;
    }

    public bool IsDBNull(int i)
    {
        var value = GetValue(i);
        return value == null || value == DBNull.Value;
    }

    public bool GetBoolean(int i) => Convert.ToBoolean(GetValue(i), CultureInfo.InvariantCulture);

    public byte GetByte(int i) => Convert.ToByte(GetValue(i), CultureInfo.InvariantCulture);

    public char GetChar(int i) => Convert.ToChar(GetValue(i), CultureInfo.InvariantCulture);

    public DateTime GetDateTime(int i) => Convert.ToDateTime(GetValue(i), CultureInfo.InvariantCulture);

    public decimal GetDecimal(int i) => Convert.ToDecimal(GetValue(i), CultureInfo.InvariantCulture);

    public double GetDouble(int i) => Convert.ToDouble(GetValue(i), CultureInfo.InvariantCulture);

    public float GetFloat(int i) => Convert.ToSingle(GetValue(i), CultureInfo.InvariantCulture);

    public Guid GetGuid(int i) => (Guid)GetValue(i);

    public short GetInt16(int i) => Convert.ToInt16(GetValue(i), CultureInfo.InvariantCulture);

    public int GetInt32(int i) => Convert.ToInt32(GetValue(i), CultureInfo.InvariantCulture);

    public long GetInt64(int i) => Convert.ToInt64(GetValue(i), CultureInfo.InvariantCulture);

    public string GetString(int i) => Convert.ToString(GetValue(i), CultureInfo.InvariantCulture)!;

    public long GetBytes(int i, long fieldOffset, byte[]? buffer, int bufferoffset, int length)
    {
        if (!(GetValue(i) is byte[] bytes))
        {
            return 0;
        }

        var count = (int)Math.Min(length, Math.Max(0, bytes.Length - fieldOffset));
        if (buffer != null && count > 0)
        {
            Array.Copy(bytes, fieldOffset, buffer, bufferoffset, count);
        }

        return count;
    }

    public long GetChars(int i, long fieldoffset, char[]? buffer, int bufferoffset, int length)
    {
        if (!(GetValue(i) is string text))
        {
            return 0;
        }

        var count = (int)Math.Min(length, Math.Max(0, text.Length - fieldoffset));
        if (buffer != null && count > 0)
        {
            text.CopyTo((int)fieldoffset, buffer, bufferoffset, count);
        }

        return count;
    }

    public IDataReader GetData(int i)
    {
        throw new NotSupportedException();
    }

    public DataTable? GetSchemaTable()
    {
        return null;
    }

    public bool NextResult()
    {
        return false;
    }

    public void Close()
    {
        _closed = true;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _closed = true;
        _enumerator.Dispose();
        GC.SuppressFinalize(this);
    }
}
