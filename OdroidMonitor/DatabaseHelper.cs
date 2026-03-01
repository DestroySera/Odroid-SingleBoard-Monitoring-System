using Npgsql;
using BCrypt.Net;
using System;
using System.Collections.Generic;

namespace OdroidMonitor
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public bool IsAdmin { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class DatabaseHelper
    {
        private const string ConnStr = "Host=오드로이드IP;Port=5432;Database=YOUR_DATABASE_NAME;Username=YOUR_DATABASE_USERNAME;Password=YOUR_PASSWORD;";

        // DB 연결 테스트
        public static bool TestConnection()
        {
            try
            {
                using (var conn = new NpgsqlConnection(ConnStr))
                {
                    conn.Open();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        // 로그인
        public static User Login(string username, string password)
        {
            try
            {
                using (var conn = new NpgsqlConnection(ConnStr))
                {
                    conn.Open();
                    var cmd = new NpgsqlCommand(
                        "SELECT id, username, password, is_admin, created_at FROM users WHERE username = @username",
                        conn);
                    cmd.Parameters.AddWithValue("username", username);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            var storedPassword = reader.GetString(2);

                            // 평문 비밀번호 또는 BCrypt 비밀번호 모두 처리
                            bool isValid = false;
                            try
                            {
                                isValid = BCrypt.Net.BCrypt.Verify(password, storedPassword);
                            }
                            catch
                            {
                                isValid = storedPassword == password;
                            }

                            if (isValid)
                            {
                                return new User
                                {
                                    Id = reader.GetInt32(0),
                                    Username = reader.GetString(1),
                                    Password = storedPassword,
                                    IsAdmin = reader.GetBoolean(3),
                                    CreatedAt = reader.GetDateTime(4)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"로그인 오류: {ex.Message}");
            }
            return null;
        }

        // 회원가입
        public static bool Register(string username, string password)
        {
            try
            {
                // 비밀번호 BCrypt 암호화
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);

                using (var conn = new NpgsqlConnection(ConnStr))
                {
                    conn.Open();
                    var cmd = new NpgsqlCommand(
                        "INSERT INTO users (username, password, is_admin) VALUES (@username, @password, FALSE)",
                        conn);
                    cmd.Parameters.AddWithValue("username", username);
                    cmd.Parameters.AddWithValue("password", hashedPassword);
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"회원가입 오류: {ex.Message}");
                return false;
            }
        }

        // 전체 유저 목록 조회 (관리자용)
        public static List<User> GetAllUsers()
        {
            var users = new List<User>();
            try
            {
                using (var conn = new NpgsqlConnection(ConnStr))
                {
                    conn.Open();
                    var cmd = new NpgsqlCommand(
                        "SELECT id, username, is_admin, created_at FROM users ORDER BY id",
                        conn);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            users.Add(new User
                            {
                                Id = reader.GetInt32(0),
                                Username = reader.GetString(1),
                                IsAdmin = reader.GetBoolean(2),
                                CreatedAt = reader.GetDateTime(3)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"유저 조회 오류: {ex.Message}");
            }
            return users;
        }

        // 유저 삭제 (관리자용)
        public static bool DeleteUser(int userId)
        {
            try
            {
                using (var conn = new NpgsqlConnection(ConnStr))
                {
                    conn.Open();
                    var cmd = new NpgsqlCommand(
                        "DELETE FROM users WHERE id = @id",
                        conn);
                    cmd.Parameters.AddWithValue("id", userId);
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"유저 삭제 오류: {ex.Message}");
                return false;
            }
        }

        // 관리자 권한 변경 (관리자용)
        public static bool UpdateAdminStatus(int userId, bool isAdmin)
        {
            try
            {
                using (var conn = new NpgsqlConnection(ConnStr))
                {
                    conn.Open();
                    var cmd = new NpgsqlCommand(
                        "UPDATE users SET is_admin = @isAdmin WHERE id = @id",
                        conn);
                    cmd.Parameters.AddWithValue("isAdmin", isAdmin);
                    cmd.Parameters.AddWithValue("id", userId);
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"권한 변경 오류: {ex.Message}");
                return false;
            }
        }

        // 비밀번호 변경 (관리자용)
        public static bool UpdatePassword(int userId, string newPassword)
        {
            try
            {
                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(newPassword);
                using (var conn = new NpgsqlConnection(ConnStr))
                {
                    conn.Open();
                    var cmd = new NpgsqlCommand(
                        "UPDATE users SET password = @password WHERE id = @id",
                        conn);
                    cmd.Parameters.AddWithValue("password", hashedPassword);
                    cmd.Parameters.AddWithValue("id", userId);
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"비밀번호 변경 오류: {ex.Message}");
                return false;
            }
        }
    }
}