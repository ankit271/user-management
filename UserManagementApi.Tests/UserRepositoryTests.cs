using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging.Abstractions;
using UserManagementApi.Data;
using UserManagementApi.DTOs;
using UserManagementApi.Models;
using UserManagementApi.Repositories;
using Xunit;

namespace UserManagementApi.Tests;

public sealed class UserRepositoryTests
{
    [Fact]
    public async Task CreateAsync_InvokesCreateStoredProcedureWithNormalizedParameters()
    {
        var expected = CreateSampleUser(10, "alice.smith", "alice@example.com");
        var connection = new RecordingDbConnection(UserColumns, [ToRow(expected)]);
        var repository = CreateRepository(connection);

        var result = await repository.CreateAsync(new CreateUserRequest
        {
            UserName = "  alice.smith  ",
            EmailId = "  alice@example.com ",
            FirstName = " Alice ",
            LastName = "   ",
            IsActive = true,
            CreatedBy = " admin ",
            IsBusinessOwner = true,
            Designation = "  Lead  "
        });

        Assert.Equal("dbo.usp_Users_Create", connection.LastCommandText);
        Assert.Equal(CommandType.StoredProcedure, connection.LastCommandType);
        Assert.Equal("alice.smith", connection.LastParameters["UserName"]);
        Assert.Equal("alice@example.com", connection.LastParameters["EmailId"]);
        Assert.Equal("Alice", connection.LastParameters["FirstName"]);
        Assert.Equal(DBNull.Value, connection.LastParameters["LastName"]);
        Assert.Equal("admin", connection.LastParameters["CreatedBy"]);
        Assert.Equal("Lead", connection.LastParameters["Designation"]);
        Assert.Equal(expected.UserId, result.UserId);
        Assert.Equal(expected.UserName, result.UserName);
    }

    [Fact]
    public async Task UpdateAsync_WhenUserExists_InvokesUpdateStoredProcedureAndReturnsUser()
    {
        var expected = CreateSampleUser(5, "alice.updated", "alice.updated@example.com", isActive: false);
        var connection = new RecordingDbConnection(UserColumns, [ToRow(expected)]);
        var repository = CreateRepository(connection);

        var result = await repository.UpdateAsync(5, new UpdateUserRequest
        {
            UserName = " alice.updated ",
            EmailId = " alice.updated@example.com ",
            FirstName = " Alice ",
            LastName = " Johnson ",
            IsActive = false,
            UpdatedBy = " superadmin ",
            IsAdmin = true,
            Designation = ""
        });

        Assert.NotNull(result);
        Assert.Equal("dbo.usp_Users_Update", connection.LastCommandText);
        Assert.Equal(CommandType.StoredProcedure, connection.LastCommandType);
        Assert.Equal(5, connection.LastParameters["UserId"]);
        Assert.Equal("alice.updated", connection.LastParameters["UserName"]);
        Assert.Equal("Johnson", connection.LastParameters["LastName"]);
        Assert.Equal(DBNull.Value, connection.LastParameters["Designation"]);
        Assert.Equal("superadmin", connection.LastParameters["UpdatedBy"]);
        Assert.Equal(expected.UserName, result.UserName);
    }

    [Fact]
    public async Task UpdateAsync_WhenUserDoesNotExist_ReturnsNull()
    {
        var connection = new RecordingDbConnection(UserColumns, []);
        var repository = CreateRepository(connection);

        var result = await repository.UpdateAsync(999, new UpdateUserRequest
        {
            UserName = "missing",
            EmailId = "missing@example.com",
            FirstName = "Missing",
            UpdatedBy = "admin",
            IsGuestUser = true
        });

        Assert.Null(result);
        Assert.Equal("dbo.usp_Users_Update", connection.LastCommandText);
        Assert.Equal(CommandType.StoredProcedure, connection.LastCommandType);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public async Task DeleteAsync_InvokesDeleteStoredProcedureAndMapsRowCount(int rowsAffected, bool expected)
    {
        var connection = new RecordingDbConnection(["RowsAffected"], [[rowsAffected]]);
        var repository = CreateRepository(connection);

        var result = await repository.DeleteAsync(42);

        Assert.Equal(expected, result);
        Assert.Equal("dbo.usp_Users_Delete", connection.LastCommandText);
        Assert.Equal(CommandType.StoredProcedure, connection.LastCommandType);
        Assert.Equal(42, connection.LastParameters["UserId"]);
    }

    [Fact]
    public async Task GetAllAsync_InvokesGetAllStoredProcedure()
    {
        var users = new[]
        {
            CreateSampleUser(1, "alice", "alice@example.com"),
            CreateSampleUser(2, "bob", "bob@example.com", isActive: false)
        };
        var connection = new RecordingDbConnection(UserColumns, users.Select(ToRow).ToArray());
        var repository = CreateRepository(connection);

        var result = await repository.GetAllAsync();

        Assert.Equal("dbo.usp_Users_GetAll", connection.LastCommandText);
        Assert.Equal(CommandType.StoredProcedure, connection.LastCommandType);
        Assert.Equal(2, result.Count);
        Assert.Equal("alice", result[0].UserName);
        Assert.Equal("bob", result[1].UserName);
    }

    [Fact]
    public async Task GetByIdAsync_InvokesGetByIdStoredProcedure()
    {
        var user = CreateSampleUser(7, "carol", "carol@example.com");
        var connection = new RecordingDbConnection(UserColumns, [ToRow(user)]);
        var repository = CreateRepository(connection);

        var result = await repository.GetByIdAsync(7);

        Assert.NotNull(result);
        Assert.Equal("dbo.usp_Users_GetById", connection.LastCommandText);
        Assert.Equal(CommandType.StoredProcedure, connection.LastCommandType);
        Assert.Equal(7, connection.LastParameters["UserId"]);
        Assert.Equal("carol", result.UserName);
    }

    [Fact]
    public async Task GetActiveAsync_InvokesGetActiveStoredProcedure()
    {
        var user = CreateSampleUser(3, "active.user", "active@example.com");
        var connection = new RecordingDbConnection(UserColumns, [ToRow(user)]);
        var repository = CreateRepository(connection);

        var result = await repository.GetActiveAsync();

        Assert.Equal("dbo.usp_Users_GetActive", connection.LastCommandText);
        Assert.Equal(CommandType.StoredProcedure, connection.LastCommandType);
        Assert.Single(result);
        Assert.Equal("active.user", result[0].UserName);
    }

    private static UserRepository CreateRepository(RecordingDbConnection connection) =>
        new(new StubConnectionFactory(connection), NullLogger<UserRepository>.Instance);

    private static readonly string[] UserColumns =
    [
        "UserId",
        "UserName",
        "EmailId",
        "FirstName",
        "LastName",
        "IsActive",
        "CreateOn",
        "CreatedBy",
        "UpdatedOn",
        "UpdatedBy",
        "IsBusinessOwner",
        "IsBusinessApprover",
        "IsAdmin",
        "IsGuestUser",
        "Designation"
    ];

    private static User CreateSampleUser(int id, string userName, string emailId, bool isActive = true) => new()
    {
        UserId = id,
        UserName = userName,
        EmailId = emailId,
        FirstName = "Test",
        LastName = null,
        IsActive = isActive,
        CreateOn = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        CreatedBy = "admin",
        UpdatedOn = null,
        UpdatedBy = null,
        IsBusinessOwner = true,
        IsBusinessApprover = false,
        IsAdmin = false,
        IsGuestUser = false,
        Designation = "Engineer"
    };

    private static object?[] ToRow(User user) =>
    [
        user.UserId,
        user.UserName,
        user.EmailId,
        user.FirstName,
        user.LastName,
        user.IsActive,
        user.CreateOn,
        user.CreatedBy,
        user.UpdatedOn,
        user.UpdatedBy,
        user.IsBusinessOwner,
        user.IsBusinessApprover,
        user.IsAdmin,
        user.IsGuestUser,
        user.Designation
    ];

    private sealed class StubConnectionFactory(IDbConnection connection) : IDbConnectionFactory
    {
        public IDbConnection CreateConnection() => connection;
    }

    private sealed class RecordingDbConnection(string[] columns, object?[][] rows) : DbConnection
    {
        private ConnectionState _state = ConnectionState.Closed;

        public string LastCommandText { get; private set; } = string.Empty;
        public CommandType LastCommandType { get; private set; }
        public Dictionary<string, object?> LastParameters { get; } = new(StringComparer.OrdinalIgnoreCase);

        [AllowNull]
        public override string ConnectionString { get; set; } = string.Empty;
        public override string Database => "UserManagementDb";
        public override string DataSource => "FakeSqlServer";
        public override string ServerVersion => "16.0";
        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName) { }
        public override void Close() => _state = ConnectionState.Closed;
        public override void Open() => _state = ConnectionState.Open;

        public override Task OpenAsync(CancellationToken cancellationToken)
        {
            _state = ConnectionState.Open;
            return Task.CompletedTask;
        }

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
            throw new NotSupportedException();

        protected override DbCommand CreateDbCommand() => new RecordingDbCommand(this, columns, rows);

        internal void RecordCommand(string commandText, CommandType commandType, RecordingDbParameterCollection parameters)
        {
            LastCommandText = commandText;
            LastCommandType = commandType;
            LastParameters.Clear();
            foreach (RecordingDbParameter param in parameters)
            {
                LastParameters[param.ParameterName.TrimStart('@')] = param.Value;
            }
        }
    }

    private sealed class RecordingDbCommand(
        RecordingDbConnection owner,
        string[] columns,
        object?[][] rows) : DbCommand
    {
        private readonly RecordingDbParameterCollection _parameters = new();

        [AllowNull]
        public override string CommandText { get; set; } = string.Empty;
        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; }
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; } = owner;
        protected override DbParameterCollection DbParameterCollection => _parameters;
        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel() { }
        public override void Prepare() { }

        public override int ExecuteNonQuery()
        {
            owner.RecordCommand(CommandText, CommandType, _parameters);
            return rows.Length;
        }

        public override object? ExecuteScalar()
        {
            owner.RecordCommand(CommandText, CommandType, _parameters);
            return rows.Length > 0 && rows[0].Length > 0 ? rows[0][0] : null;
        }

        public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken) =>
            Task.FromResult(ExecuteScalar());

        protected override DbParameter CreateDbParameter() => new RecordingDbParameter();

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            owner.RecordCommand(CommandText, CommandType, _parameters);
            return new RecordingDbDataReader(columns, rows);
        }

        protected override Task<DbDataReader> ExecuteDbDataReaderAsync(
            CommandBehavior behavior,
            CancellationToken cancellationToken) =>
            Task.FromResult(ExecuteDbDataReader(behavior));
    }

    private sealed class RecordingDbParameter : DbParameter
    {
        public override DbType DbType { get; set; }
        public override ParameterDirection Direction { get; set; }
        public override bool IsNullable { get; set; }
        [AllowNull]
        public override string ParameterName { get; set; } = string.Empty;
        [AllowNull]
        public override string SourceColumn { get; set; } = string.Empty;
        public override object? Value { get; set; }
        public override bool SourceColumnNullMapping { get; set; }
        public override int Size { get; set; }
        public override void ResetDbType() { }
    }

    private sealed class RecordingDbParameterCollection : DbParameterCollection
    {
        private readonly List<DbParameter> _items = [];

        public override int Count => _items.Count;
        public override object SyncRoot => ((ICollection)_items).SyncRoot;

        public override int Add(object value)
        {
            _items.Add((DbParameter)value);
            return _items.Count - 1;
        }

        public override void AddRange(Array values)
        {
            foreach (DbParameter value in values)
            {
                _items.Add(value);
            }
        }

        public override void Clear() => _items.Clear();
        public override bool Contains(object value) => _items.Contains((DbParameter)value);
        public override bool Contains(string value) => IndexOf(value) >= 0;
        public override void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);
        public override IEnumerator GetEnumerator() => _items.GetEnumerator();
        public override int IndexOf(object value) => _items.IndexOf((DbParameter)value);
        public override int IndexOf(string parameterName) => _items.FindIndex(p => p.ParameterName == parameterName);
        public override void Insert(int index, object value) => _items.Insert(index, (DbParameter)value);
        public override void Remove(object value) => _items.Remove((DbParameter)value);
        public override void RemoveAt(int index) => _items.RemoveAt(index);
        public override void RemoveAt(string parameterName)
        {
            var idx = IndexOf(parameterName);
            if (idx >= 0) _items.RemoveAt(idx);
        }

        protected override DbParameter GetParameter(int index) => _items[index];
        protected override DbParameter GetParameter(string parameterName) => _items[IndexOf(parameterName)];
        protected override void SetParameter(int index, DbParameter value) => _items[index] = value;
        protected override void SetParameter(string parameterName, DbParameter value) => _items[IndexOf(parameterName)] = value;
    }

    private sealed class RecordingDbDataReader(string[] columns, object?[][] rows) : DbDataReader
    {
        private int _index = -1;

        public override int FieldCount => columns.Length;
        public override int RecordsAffected => rows.Length;
        public override bool HasRows => rows.Length > 0;
        public override bool IsClosed => false;
        public override int Depth => 0;
        public override object this[int ordinal] => GetValue(ordinal);
        public override object this[string name] => GetValue(GetOrdinal(name));

        public override bool Read() => ++_index < rows.Length;
        public override Task<bool> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Read());
        public override bool NextResult() => false;
        public override Task<bool> NextResultAsync(CancellationToken cancellationToken) => Task.FromResult(false);

        public override string GetName(int ordinal) => columns[ordinal];
        public override int GetOrdinal(string name) => Array.FindIndex(columns, c => c.Equals(name, StringComparison.OrdinalIgnoreCase));
        public override Type GetFieldType(int ordinal) => rows.Length > 0 && rows[0][ordinal] is { } v ? v.GetType() : typeof(object);
        public override string GetDataTypeName(int ordinal) => GetFieldType(ordinal).Name;
        public override object GetValue(int ordinal) => rows[_index][ordinal] ?? DBNull.Value;
        public override bool IsDBNull(int ordinal) => rows[_index][ordinal] is null or DBNull;
        public override Task<bool> IsDBNullAsync(int ordinal, CancellationToken cancellationToken) => Task.FromResult(IsDBNull(ordinal));

        public override int GetValues(object[] values)
        {
            var count = Math.Min(values.Length, FieldCount);
            for (var i = 0; i < count; i++) values[i] = GetValue(i);
            return count;
        }

        public override bool GetBoolean(int ordinal) => Convert.ToBoolean(GetValue(ordinal));
        public override byte GetByte(int ordinal) => Convert.ToByte(GetValue(ordinal));
        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => 0;
        public override char GetChar(int ordinal) => Convert.ToChar(GetValue(ordinal));
        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => 0;
        public override DateTime GetDateTime(int ordinal) => Convert.ToDateTime(GetValue(ordinal));
        public override decimal GetDecimal(int ordinal) => Convert.ToDecimal(GetValue(ordinal));
        public override double GetDouble(int ordinal) => Convert.ToDouble(GetValue(ordinal));
        public override float GetFloat(int ordinal) => Convert.ToSingle(GetValue(ordinal));
        public override Guid GetGuid(int ordinal) => (Guid)GetValue(ordinal);
        public override short GetInt16(int ordinal) => Convert.ToInt16(GetValue(ordinal));
        public override int GetInt32(int ordinal) => Convert.ToInt32(GetValue(ordinal));
        public override long GetInt64(int ordinal) => Convert.ToInt64(GetValue(ordinal));
        public override string GetString(int ordinal) => Convert.ToString(GetValue(ordinal)) ?? string.Empty;
        public override IEnumerator GetEnumerator() => new DbEnumerator(this);
    }
}
