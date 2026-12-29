using biblioteca.Model;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System;
namespace biblioteca.Services
{
    public enum LoanFilter { Open, Overdue, Returned, All }

    public class ConnectionDatabaseService
    {
        private readonly SettingsService settingsService;
        private readonly string _connectionString;

        public ConnectionDatabaseService()
        {
            settingsService = App.ServiceProvider.GetRequiredService<SettingsService>();
            Settings settings = settingsService.LoadSettings();
            _connectionString = settings.ConnectionOffline;
        }

        public async Task InitializeDatabase()
        {
            string _tabelaUsers = @"CREATE TABLE IF NOT EXISTS users (
                id INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                name  VARCHAR(100) NOT NULL,
                email VARCHAR(150) NOT NULL UNIQUE,
                perfil VARCHAR(20)  NOT NULL DEFAULT 'bibliotecario'
                CHECK (perfil IN ('admin', 'bibliotecario')),
                password_hash BYTEA NOT NULL,
                salt BYTEA NOT NULL,
                active BOOLEAN NOT NULL DEFAULT TRUE,
                created_at TIMESTAMPTZ  NOT NULL DEFAULT now()
            );";
            string _tabelaBooks = @"CREATE TABLE IF NOT EXISTS books (
                id         INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                title      VARCHAR(200) NOT NULL,
                author     VARCHAR(150) NOT NULL,
                category   VARCHAR(80)  NOT NULL DEFAULT '',
                edition    INT          NOT NULL DEFAULT 1,
                volume     INT          NOT NULL DEFAULT 1,
                isbn       VARCHAR(20)  NOT NULL DEFAULT '',
                active     BOOLEAN      NOT NULL DEFAULT TRUE,
                published_at DATE NULL,
                copies INT NOT NULL DEFAULT 1 CHECK (copies >= 0),
                created_at TIMESTAMPTZ  NOT NULL DEFAULT now()
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_books_isbn ON books (isbn) WHERE isbn <> '';";
            string _tabelaMembers = @"CREATE TABLE IF NOT EXISTS members (
                id INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                name   VARCHAR(100) NOT NULL,
                email  VARCHAR(150) NOT NULL DEFAULT '',
                phone  VARCHAR(30)  NOT NULL DEFAULT '',
                active BOOLEAN NOT NULL DEFAULT TRUE,
                created_at TIMESTAMPTZ  NOT NULL DEFAULT now()
            );";
            string _tabelaLoans = @"CREATE TABLE IF NOT EXISTS loans (
    id          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    book_id     INT NOT NULL REFERENCES books(id),
    member_id   INT NOT NULL REFERENCES members(id),
    user_id     INT NOT NULL REFERENCES users(id),
    loaned_at   TIMESTAMPTZ NOT NULL DEFAULT now(),
    due_at      TIMESTAMPTZ NOT NULL,
    returned_at TIMESTAMPTZ NULL
);";
            string _tabelaReservations = @"CREATE TABLE IF NOT EXISTS reservations (
    id          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    book_id     INT NOT NULL REFERENCES books(id),
    member_id   INT NOT NULL REFERENCES members(id),
    reserved_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    status      VARCHAR(20) NOT NULL DEFAULT 'pendente'
                CHECK (status IN ('pendente', 'cumprida', 'cancelada'))
);";
            string _tabelaThemes = @"
CREATE TABLE IF NOT EXISTS themes (
    id   SERIAL PRIMARY KEY,
    name TEXT NOT NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_themes_name ON themes (lower(name));

ALTER TABLE books ADD COLUMN IF NOT EXISTS theme_id INTEGER REFERENCES themes(id);";

            string[] comandos = { _tabelaUsers, _tabelaBooks, _tabelaMembers, _tabelaLoans, _tabelaReservations,_tabelaThemes };

            using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            using var tx = await conn.BeginTransactionAsync();

            foreach (var sql in comandos) {
                using var cmd = new NpgsqlCommand(sql, conn, tx);
                await cmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }

        //——————————————————————————User——————————————————————————//

        public async Task<int> CreateUser(string name, string email, string perfil, byte[] hash, byte[] salt)
        {
            const string sql = @"INSERT INTO users (name, email, perfil, password_hash, salt)
                         VALUES (@name, @email, @perfil, @hash, @salt)
                         RETURNING id";

            using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("email", email.Trim().ToLowerInvariant());
            cmd.Parameters.AddWithValue("perfil", perfil);
            cmd.Parameters.AddWithValue("hash", hash);
            cmd.Parameters.AddWithValue("salt", salt);
            return (int)( await cmd.ExecuteScalarAsync() )!;
        }

        public async Task<(User User, byte[] Hash, byte[] Salt)?> ObterCredenciais(string email)
        {
            const string sql = @"SELECT id, name, email, perfil, password_hash, salt
                         FROM users
                         WHERE email = @email AND active = TRUE";

            using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("email", email);
            using var reader = await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            var user = new User
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Email = reader.GetString(2),
                Perfil = reader.GetString(3)
            };
            return (user, (byte[])reader["password_hash"], (byte[])reader["salt"]);
        }

        public async Task<bool> ExisteAlgumUtilizador()
        {
            const string sql = "SELECT EXISTS (SELECT 1 FROM users)";

            using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            using var cmd = new NpgsqlCommand(sql, conn);
            return (bool)( await cmd.ExecuteScalarAsync() )!;
        }

        //——————————————————————————Books——————————————————————————//

        public async Task<List<Book>> GetBooks(string? search = null, bool onlyActive = true)
        {
            var books = new List<Book>();
            var term = search?.Trim() ?? "";

            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
SELECT b.id, b.title, b.author, b.theme_id, COALESCE(t.name, ''),
       b.edition, b.volume, b.isbn, b.published_at, b.copies, b.active,
       (b.copies - COUNT(l.id) FILTER (WHERE l.returned_at IS NULL))::int
FROM books b
LEFT JOIN themes t ON t.id = b.theme_id
LEFT JOIN loans l ON l.book_id = b.id
WHERE (@onlyActive = FALSE OR b.active = TRUE)
  AND (@search = ''
       OR b.title ILIKE @like
       OR b.author ILIKE @like
       OR b.isbn ILIKE @like
       OR t.name ILIKE @like)
GROUP BY b.id, t.name
ORDER BY b.title;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("onlyActive", onlyActive);
            cmd.Parameters.AddWithValue("search", term);
            cmd.Parameters.AddWithValue("like", $"%{term}%");

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) {
                books.Add(new Book
                {
                    ID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Author = reader.GetString(2),
                    ThemeID = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    ThemeName = reader.GetString(4),
                    Edition = reader.GetInt32(5),
                    Volume = reader.GetInt32(6),
                    Isbn = reader.GetString(7),
                    PublishedAt = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                    Copies = reader.GetInt32(9),
                    Active = reader.GetBoolean(10),
                    AvailableCopies = reader.GetInt32(11)
                });
            }

            return books;
        }

        public async Task CreateBook(Book book)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"INSERT INTO books (title, author, theme_id, edition, volume, isbn, published_at, copies)
                         VALUES (@title, @author, @theme, @edition, @volume, @isbn, @published, @copies);";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("title", book.Title.Trim());
            cmd.Parameters.AddWithValue("author", book.Author.Trim());
            cmd.Parameters.AddWithValue("theme", (object?)book.ThemeID ?? DBNull.Value);
            cmd.Parameters.AddWithValue("edition", book.Edition);
            cmd.Parameters.AddWithValue("volume", book.Volume);
            cmd.Parameters.AddWithValue("isbn", book.Isbn.Trim());
            cmd.Parameters.AddWithValue("published", (object?)book.PublishedAt ?? DBNull.Value);
            cmd.Parameters.AddWithValue("copies", book.Copies);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> UpdateBook(Book book)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
UPDATE books
SET title = @title, author = @author, theme_id = @theme,
    edition = @edition, volume = @volume, isbn = @isbn,
    published_at = @published, copies = @copies
WHERE id = @id
  AND @copies >= (SELECT COUNT(*) FROM loans
                  WHERE book_id = @id AND returned_at IS NULL);";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", book.ID);
            cmd.Parameters.AddWithValue("title", book.Title.Trim());
            cmd.Parameters.AddWithValue("author", book.Author.Trim());
            cmd.Parameters.AddWithValue("theme", (object?)book.ThemeID ?? DBNull.Value);
            cmd.Parameters.AddWithValue("edition", book.Edition);
            cmd.Parameters.AddWithValue("volume", book.Volume);
            cmd.Parameters.AddWithValue("isbn", book.Isbn.Trim());
            cmd.Parameters.AddWithValue("published", (object?)book.PublishedAt ?? DBNull.Value);
            cmd.Parameters.AddWithValue("copies", book.Copies);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<List<Theme>> GetThemes()
        {
            var themes = new List<Theme>();

            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand("SELECT id, name FROM themes ORDER BY name;", conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) {
                themes.Add(new Theme { ID = reader.GetInt32(0), Name = reader.GetString(1) });
            }

            return themes;
        }

        public async Task<bool> CreateTheme(string name)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = "INSERT INTO themes (name) VALUES (@name) ON CONFLICT DO NOTHING;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", name.Trim());

            return await cmd.ExecuteNonQueryAsync() > 0;  // false = já existe
        }

        public async Task<bool> SetBookActive(int id, bool active)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
        UPDATE books SET active = @active
        WHERE id = @id
          AND (@active = TRUE
               OR NOT EXISTS (SELECT 1 FROM loans
                              WHERE book_id = @id AND returned_at IS NULL));";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("active", active);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<(int Active, int Inactive, int Available, int Borrowed, int TotalCopies)> GetBookCounts()
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
        SELECT COUNT(*) FILTER (WHERE b.active)::int,
               COUNT(*) FILTER (WHERE NOT b.active)::int,
               COUNT(*) FILTER (WHERE b.active AND b.copies > COALESCE(o.total, 0))::int,
               COALESCE(SUM(o.total), 0)::int,
               COALESCE(SUM(b.copies) FILTER (WHERE b.active), 0)::int
        FROM books b
        LEFT JOIN (SELECT book_id, COUNT(*) AS total
                   FROM loans
                   WHERE returned_at IS NULL
                   GROUP BY book_id) o ON o.book_id = b.id;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();

            return (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4));
        }
        //——————————————————————————Members——————————————————————————//

        public async Task<List<Member>> GetMembers(string? search = null, bool onlyActive = true)
        {
            var members = new List<Member>();
            var term = search?.Trim() ?? "";

            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
        SELECT id, name, email, phone, active
        FROM members
        WHERE (@onlyActive = FALSE OR active = TRUE)
          AND (@search = ''
               OR name  ILIKE @like
               OR email ILIKE @like
               OR phone ILIKE @like)
        ORDER BY name;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("onlyActive", onlyActive);
            cmd.Parameters.AddWithValue("search", term);
            cmd.Parameters.AddWithValue("like", $"%{term}%");

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) {
                members.Add(new Member
                {
                    ID = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Email = reader.GetString(2),
                    Phone = reader.GetString(3),
                    Active = reader.GetBoolean(4)
                });
            }

            return members;
        }

        public async Task CreateMember(Member member)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"INSERT INTO members (name, email, phone)
                         VALUES (@name, @email, @phone);";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", member.Name.Trim());
            cmd.Parameters.AddWithValue("email", member.Email.Trim());
            cmd.Parameters.AddWithValue("phone", member.Phone.Trim());
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateMember(Member member)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"UPDATE members
                         SET name = @name, email = @email, phone = @phone
                         WHERE id = @id;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", member.ID);
            cmd.Parameters.AddWithValue("name", member.Name.Trim());
            cmd.Parameters.AddWithValue("email", member.Email.Trim());
            cmd.Parameters.AddWithValue("phone", member.Phone.Trim());
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> SetMemberActive(int id, bool active)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
        UPDATE members SET active = @active
        WHERE id = @id
          AND (@active = TRUE
               OR NOT EXISTS (SELECT 1 FROM loans
                              WHERE member_id = @id AND returned_at IS NULL));";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("active", active);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<(int Active, int Inactive, int WithLoans)> GetMemberCounts()
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
        SELECT COUNT(*) FILTER (WHERE active)::int,
               COUNT(*) FILTER (WHERE NOT active)::int,
               COUNT(*) FILTER (WHERE EXISTS (SELECT 1 FROM loans l
                                              WHERE l.member_id = m.id
                                                AND l.returned_at IS NULL))::int
        FROM members m;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();

            return (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2));
        }

        //——————————————————————————Loans——————————————————————————//

        public async Task<List<Loan>> GetLoans(string? search = null, LoanFilter filter = LoanFilter.Open)
        {
            var loans = new List<Loan>();
            var term = search?.Trim() ?? "";

            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
        SELECT l.id, l.book_id, b.title, l.member_id, m.name,
               l.loaned_at, l.due_at, l.returned_at
        FROM loans l
        JOIN books b   ON b.id = l.book_id
        JOIN members m ON m.id = l.member_id
      WHERE (@filter = 3
    OR (@filter = 0 AND l.returned_at IS NULL)
    OR (@filter = 1 AND l.returned_at IS NULL AND l.due_at < now())
    OR (@filter = 2 AND l.returned_at IS NOT NULL))
        ORDER BY l.loaned_at DESC;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("filter", (int)filter);
            cmd.Parameters.AddWithValue("search", term);
            cmd.Parameters.AddWithValue("like", $"%{term}%");

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync()) {
                loans.Add(new Loan
                {
                    ID = reader.GetInt32(0),
                    BookID = reader.GetInt32(1),
                    BookTitle = reader.GetString(2),
                    MemberID = reader.GetInt32(3),
                    MemberName = reader.GetString(4),
                    LoanedAt = reader.GetDateTime(5).ToLocalTime(),
                    DueAt = reader.GetDateTime(6).ToLocalTime(),
                    ReturnedAt = reader.IsDBNull(7) ? null : reader.GetDateTime(7).ToLocalTime()
                });
            }

            return loans;
        }

        public async Task<LoanResult> CreateLoan(int bookId, int memberId, int userId, int days)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();

            // 1) bloqueia a linha do livro: outro empréstimo do mesmo livro espera aqui até esta transação acabar
            int copies;
            await using (var cmd = new NpgsqlCommand(
                "SELECT copies FROM books WHERE id = @id AND active = TRUE FOR UPDATE;", conn, tx)) {
                cmd.Parameters.AddWithValue("id", bookId);
                var result = await cmd.ExecuteScalarAsync();

                if (result == null) {
                    return LoanResult.BookUnavailable;
                }

                copies = (int)result;
            }

            // 2) o membro tem de estar ativo
            await using (var cmd = new NpgsqlCommand(
                "SELECT EXISTS (SELECT 1 FROM members WHERE id = @id AND active = TRUE);", conn, tx)) {
                cmd.Parameters.AddWithValue("id", memberId);

                if (!(bool)( await cmd.ExecuteScalarAsync() )!) {
                    return LoanResult.MemberInactive;
                }
            }

            // 3) ainda há exemplares?
            await using (var cmd = new NpgsqlCommand(
                "SELECT COUNT(*) FROM loans WHERE book_id = @id AND returned_at IS NULL;", conn, tx)) {
                cmd.Parameters.AddWithValue("id", bookId);
                long open = (long)( await cmd.ExecuteScalarAsync() )!;

                if (open >= copies) {
                    return LoanResult.BookUnavailable;
                }
            }

            // 4) cria o empréstimo
            await using (var cmd = new NpgsqlCommand(
                @"INSERT INTO loans (book_id, member_id, user_id, due_at)
          VALUES (@book, @member, @user, now() + (@days * interval '1 day'));", conn, tx)) {
                cmd.Parameters.AddWithValue("book", bookId);
                cmd.Parameters.AddWithValue("member", memberId);
                cmd.Parameters.AddWithValue("user", userId);
                cmd.Parameters.AddWithValue("days", days);
                await cmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return LoanResult.Ok;
        }

        public async Task<bool> ReturnLoan(int loanId)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = "UPDATE loans SET returned_at = now() WHERE id = @id AND returned_at IS NULL;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", loanId);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> UndoReturnLoan(int loanId)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var tx = await conn.BeginTransactionAsync();

            // bloqueia o livro, como no CreateLoan
            const string lockSql = @"SELECT id FROM books
        WHERE id = (SELECT book_id FROM loans WHERE id = @id)
        FOR UPDATE;";

            await using (var cmd = new NpgsqlCommand(lockSql, conn, tx)) {
                cmd.Parameters.AddWithValue("id", loanId);
                await cmd.ExecuteScalarAsync();
            }

            const string sql = @"UPDATE loans l SET returned_at = NULL
        FROM books b, members m
        WHERE l.id = @id AND l.returned_at IS NOT NULL
          AND b.id = l.book_id AND b.active
          AND m.id = l.member_id AND m.active
          AND b.copies > (SELECT COUNT(*) FROM loans x
                          WHERE x.book_id = l.book_id AND x.returned_at IS NULL);";

            bool ok;
            await using (var cmd = new NpgsqlCommand(sql, conn, tx)) {
                cmd.Parameters.AddWithValue("id", loanId);
                ok = await cmd.ExecuteNonQueryAsync() > 0;
            }

            await tx.CommitAsync();
            return ok;
        }

        public async Task<(int Open, int Overdue, int Returned, int DueSoon)> GetLoanCounts()
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            const string sql = @"
        SELECT COUNT(*) FILTER (WHERE returned_at IS NULL)::int,
               COUNT(*) FILTER (WHERE returned_at IS NULL AND due_at < now())::int,
               COUNT(*) FILTER (WHERE returned_at IS NOT NULL)::int,
               COUNT(*) FILTER (WHERE returned_at IS NULL
                                  AND due_at >= now()
                                  AND due_at < now() + interval '3 days')::int
        FROM loans;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();

            return (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3));
        }

    }
}