using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace Game2048
{
    public class PlayerStats
    {
        public string PlayerName { get; set; }
        public int TotalGames { get; set; }
        public long TotalScore { get; set; }
        public double AverageScore { get; set; }
        public int BestScore { get; set; }
        public int BestTile { get; set; }
        public int WinCount { get; set; }
    }

    public class TopScore
    {
        public int Rank { get; set; }
        public string PlayerName { get; set; }
        public int Score { get; set; }
        public int Moves { get; set; }
        public int MaxTile { get; set; }
        public DateTime GameDate { get; set; }
        public string Victory { get; set; }
    }

    public class UserInfo
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public DateTime RegistrationDate { get; set; }
        public string Role { get; set; }
        public int TotalGames { get; set; }
        public int BestScore { get; set; }
    }

    public class Database
    {
        private string connectionString = @"Data Source=DESKTOP-O2LS1O4\SQLEXPRESS01;Initial Catalog=GAME2048;Integrated Security=True;TrustServerCertificate=True;";

        public bool TestConnection()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        public bool AnyUserExists()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT COUNT(*) FROM Users";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    int count = (int)cmd.ExecuteScalar();
                    return count > 0;
                }
            }
        }

        public bool RegisterUser(string username, string password, string role = "user")
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @Username";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Username", username);
                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0) return false;
                    }

                    string salt = PasswordHelper.GenerateSalt();
                    string hash = PasswordHelper.HashPassword(password, salt);

                    string insertUser = "INSERT INTO Users (Username, PasswordHash, Salt, RegistrationDate, Role) VALUES (@Username, @Hash, @Salt, @Date, @Role)";
                    using (SqlCommand cmd = new SqlCommand(insertUser, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.Parameters.AddWithValue("@Hash", hash);
                        cmd.Parameters.AddWithValue("@Salt", salt);
                        cmd.Parameters.AddWithValue("@Date", DateTime.Now);
                        cmd.Parameters.AddWithValue("@Role", role);
                        cmd.ExecuteNonQuery();
                    }

                    string insertPlayer = "INSERT INTO Players (PlayerName) VALUES (@PlayerName)";
                    using (SqlCommand playerCmd = new SqlCommand(insertPlayer, conn))
                    {
                        playerCmd.Parameters.AddWithValue("@PlayerName", username);
                        playerCmd.ExecuteNonQuery();
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка регистрации: {ex.Message}");
                return false;
            }
        }

        public bool CheckUser(string username, string password, out string role)
        {
            role = null;
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT PasswordHash, Salt, Role FROM Users WHERE Username = @Username";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string hash = reader.GetString(0);
                                string salt = reader.GetString(1);
                                role = reader.GetString(2);
                                return PasswordHelper.VerifyPassword(password, hash, salt);
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка проверки: {ex.Message}"); }
            return false;
        }

        public string GetUserRole(string username)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT Role FROM Users WHERE Username = @Username";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Username", username);
                    object result = cmd.ExecuteScalar();
                    return result?.ToString() ?? "user";
                }
            }
        }

        public bool UpdateUserRole(string username, string newRole)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "UPDATE Users SET Role = @Role WHERE Username = @Username";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Role", newRole);
                        cmd.Parameters.AddWithValue("@Username", username);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка изменения роли: {ex.Message}");
                return false;
            }
        }

        public int SaveGameResult(string playerName, int score, int moves, int maxTile, int gameDuration = 0, bool isWin = false)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        int playerId;
                        string getPlayerIdQuery = "SELECT PlayerID FROM Players WHERE PlayerName = @PlayerName";
                        using (SqlCommand cmd = new SqlCommand(getPlayerIdQuery, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@PlayerName", playerName);
                            object result = cmd.ExecuteScalar();
                            if (result != null) playerId = Convert.ToInt32(result);
                            else
                            {
                                string insertPlayer = "INSERT INTO Players (PlayerName) VALUES (@PlayerName); SELECT SCOPE_IDENTITY();";
                                using (SqlCommand insertCmd = new SqlCommand(insertPlayer, conn, transaction))
                                {
                                    insertCmd.Parameters.AddWithValue("@PlayerName", playerName);
                                    playerId = Convert.ToInt32(insertCmd.ExecuteScalar());
                                }
                            }
                        }

                        string insertScore = @"
                            INSERT INTO HighScores (PlayerID, Score, Moves, MaxTile, GameDate, GameDuration, IsWin) 
                            VALUES (@PlayerID, @Score, @Moves, @MaxTile, @Date, @Duration, @IsWin);
                            SELECT SCOPE_IDENTITY();";
                        using (SqlCommand cmd = new SqlCommand(insertScore, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@PlayerID", playerId);
                            cmd.Parameters.AddWithValue("@Score", score);
                            cmd.Parameters.AddWithValue("@Moves", moves);
                            cmd.Parameters.AddWithValue("@MaxTile", maxTile);
                            cmd.Parameters.AddWithValue("@Date", DateTime.Now);
                            cmd.Parameters.AddWithValue("@Duration", gameDuration);
                            cmd.Parameters.AddWithValue("@IsWin", isWin);
                            int scoreId = Convert.ToInt32(cmd.ExecuteScalar());

                            string updateStats = @"
                                UPDATE Players 
                                SET TotalGames = TotalGames + 1, 
                                    TotalScore = TotalScore + @Score, 
                                    BestScore = CASE WHEN @Score > BestScore THEN @Score ELSE BestScore END 
                                WHERE PlayerID = @PlayerID";
                            using (SqlCommand updateCmd = new SqlCommand(updateStats, conn, transaction))
                            {
                                updateCmd.Parameters.AddWithValue("@PlayerID", playerId);
                                updateCmd.Parameters.AddWithValue("@Score", score);
                                updateCmd.ExecuteNonQuery();
                            }

                            transaction.Commit();
                            return scoreId;
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка сохранения: {ex.Message}"); return -1; }
        }

        public List<TopScore> GetTopScores(int topCount = 10)
        {
            var scores = new List<TopScore>();
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT TOP (@TopCount) 
                            ROW_NUMBER() OVER (ORDER BY h.Score DESC) AS Rank,
                            p.PlayerName, h.Score, h.Moves, h.MaxTile, h.GameDate,
                            CASE WHEN h.IsWin = 1 THEN 'Да' ELSE 'Нет' END AS Victory
                        FROM HighScores h
                        INNER JOIN Players p ON h.PlayerID = p.PlayerID
                        ORDER BY h.Score DESC";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TopCount", topCount);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            int rank = 1;
                            while (reader.Read())
                            {
                                scores.Add(new TopScore
                                {
                                    Rank = rank++,
                                    PlayerName = reader["PlayerName"].ToString(),
                                    Score = Convert.ToInt32(reader["Score"]),
                                    Moves = Convert.ToInt32(reader["Moves"]),
                                    MaxTile = Convert.ToInt32(reader["MaxTile"]),
                                    GameDate = Convert.ToDateTime(reader["GameDate"]),
                                    Victory = reader["Victory"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка загрузки рекордов: {ex.Message}"); }
            return scores;
        }

        public PlayerStats GetPlayerStats(string playerName)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            p.PlayerName, p.TotalGames, p.TotalScore,
                            ISNULL(AVG(CAST(h.Score AS FLOAT)), 0) AS AverageScore,
                            ISNULL(MAX(h.Score), 0) AS BestScore,
                            ISNULL(MAX(h.MaxTile), 0) AS BestTile,
                            ISNULL(COUNT(CASE WHEN h.IsWin = 1 THEN 1 END), 0) AS WinCount
                        FROM Players p
                        LEFT JOIN HighScores h ON p.PlayerID = h.PlayerID
                        WHERE p.PlayerName = @PlayerName
                        GROUP BY p.PlayerName, p.TotalGames, p.TotalScore";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@PlayerName", playerName);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new PlayerStats
                                {
                                    PlayerName = reader["PlayerName"].ToString(),
                                    TotalGames = Convert.ToInt32(reader["TotalGames"]),
                                    TotalScore = Convert.ToInt64(reader["TotalScore"]),
                                    AverageScore = Convert.ToDouble(reader["AverageScore"]),
                                    BestScore = Convert.ToInt32(reader["BestScore"]),
                                    BestTile = Convert.ToInt32(reader["BestTile"]),
                                    WinCount = Convert.ToInt32(reader["WinCount"])
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка статистики: {ex.Message}"); }
            return null;
        }

        public List<UserInfo> GetAllUsers()
        {
            var users = new List<UserInfo>();
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT u.UserID, u.Username, u.RegistrationDate, u.Role,
                               ISNULL(p.TotalGames, 0) AS TotalGames,
                               ISNULL(p.BestScore, 0) AS BestScore
                        FROM Users u
                        LEFT JOIN Players p ON u.Username = p.PlayerName
                        ORDER BY u.RegistrationDate";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            users.Add(new UserInfo
                            {
                                UserID = reader.GetInt32(0),
                                Username = reader.GetString(1),
                                RegistrationDate = reader.GetDateTime(2),
                                Role = reader.GetString(3),
                                TotalGames = reader.GetInt32(4),
                                BestScore = reader.GetInt32(5)
                            });
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка списка: {ex.Message}"); }
            return users;
        }

        public bool DeleteUser(string username)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        int? playerId = null;
                        string getPlayerId = "SELECT PlayerID FROM Players WHERE PlayerName = @name";
                        using (SqlCommand cmdGet = new SqlCommand(getPlayerId, conn, transaction))
                        {
                            cmdGet.Parameters.AddWithValue("@name", username);
                            object result = cmdGet.ExecuteScalar();
                            if (result != null) playerId = Convert.ToInt32(result);
                        }

                        if (playerId.HasValue)
                        {
                            using (SqlCommand cmdDel = new SqlCommand("DELETE FROM HighScores WHERE PlayerID = @pid", conn, transaction))
                            {
                                cmdDel.Parameters.AddWithValue("@pid", playerId.Value);
                                cmdDel.ExecuteNonQuery();
                            }
                            using (SqlCommand cmdDel = new SqlCommand("DELETE FROM Players WHERE PlayerID = @pid", conn, transaction))
                            {
                                cmdDel.Parameters.AddWithValue("@pid", playerId.Value);
                                cmdDel.ExecuteNonQuery();
                            }
                        }

                        using (SqlCommand cmdDel = new SqlCommand("DELETE FROM Users WHERE Username = @name", conn, transaction))
                        {
                            cmdDel.Parameters.AddWithValue("@name", username);
                            cmdDel.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления: {ex.Message}");
                return false;
            }
        }
    }
}