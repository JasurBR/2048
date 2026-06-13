using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Collections.Generic;

namespace Game2048
{
    public partial class MainWindow : Window
    {
        private const int Size = 4;
        private int[,] grid;
        private Border[,] cells;
        private TextBlock[,] cellTexts;
        private Random random = new Random();
        private int score = 0;
        private int moves = 0;
        private int maxTile = 2;
        private Database db;
        private string currentUser;
        private string userRole;
        private DateTime gameStartTime;

        public MainWindow()
        {
            InitializeComponent();
            ShowLoginWindow();
        }

        private void ShowLoginWindow()
        {
            var registerWindow = new RegisterWindow();
            if (registerWindow.ShowDialog() == true)
            {
                currentUser = registerWindow.LoggedInUser;
                userRole = registerWindow.UserRole;
                CurrentPlayerName.Text = currentUser;
                UserInfoText.Text = $"👤 {currentUser}";

                db = new Database();

                // Кнопка админ-панели видна только владельцу или администратору
                if (userRole == "owner" || userRole == "admin")
                    AdminButton.Visibility = Visibility.Visible;
                else
                    AdminButton.Visibility = Visibility.Collapsed;

                InitializeGame();
                LoadHighScores();
                gameStartTime = DateTime.Now;
            }
            else
            {
                Application.Current.Shutdown();
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e) => this.Focus();

        private void InitializeGame()
        {
            grid = new int[Size, Size];
            cells = new Border[Size, Size];
            cellTexts = new TextBlock[Size, Size];
            score = 0;
            moves = 0;
            maxTile = 2;
            gameStartTime = DateTime.Now;
            UpdateScore();
            UpdateMoves();

            GameGrid.Children.Clear();
            GameGrid.RowDefinitions.Clear();
            GameGrid.ColumnDefinitions.Clear();
            for (int i = 0; i < Size; i++)
            {
                GameGrid.RowDefinitions.Add(new RowDefinition());
                GameGrid.ColumnDefinitions.Add(new ColumnDefinition());
            }

            for (int i = 0; i < Size; i++)
            {
                for (int j = 0; j < Size; j++)
                {
                    Border cell = new Border { CornerRadius = new CornerRadius(12), Margin = new Thickness(6), Background = new SolidColorBrush(Color.FromRgb(205, 193, 180)) };
                    TextBlock textBlock = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 32, FontWeight = FontWeights.Bold };
                    cell.Child = textBlock;
                    Grid.SetRow(cell, i);
                    Grid.SetColumn(cell, j);
                    GameGrid.Children.Add(cell);
                    cells[i, j] = cell;
                    cellTexts[i, j] = textBlock;
                }
            }

            AddNewTile();
            AddNewTile();
            UpdateUI();
        }

        private void AddNewTile()
        {
            var emptyCells = new List<(int, int)>();
            for (int i = 0; i < Size; i++)
                for (int j = 0; j < Size; j++)
                    if (grid[i, j] == 0) emptyCells.Add((i, j));
            if (emptyCells.Count == 0) return;
            var position = emptyCells[random.Next(emptyCells.Count)];
            int value = random.Next(10) < 9 ? 2 : 4;
            grid[position.Item1, position.Item2] = value;
            if (value > maxTile) maxTile = value;
            var animation = new DoubleAnimation { From = 0, To = 1, Duration = TimeSpan.FromMilliseconds(150), EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 5 } };
            cells[position.Item1, position.Item2].BeginAnimation(OpacityProperty, animation);
        }

        private Color GetColorForValue(int value)
        {
            switch (value)
            {
                case 0: return Color.FromRgb(205, 193, 180);
                case 2: return Color.FromRgb(238, 228, 218);
                case 4: return Color.FromRgb(237, 224, 200);
                case 8: return Color.FromRgb(242, 177, 121);
                case 16: return Color.FromRgb(245, 149, 99);
                case 32: return Color.FromRgb(246, 124, 95);
                case 64: return Color.FromRgb(246, 94, 59);
                case 128: return Color.FromRgb(237, 207, 114);
                case 256: return Color.FromRgb(237, 204, 97);
                case 512: return Color.FromRgb(237, 200, 80);
                case 1024: return Color.FromRgb(237, 197, 63);
                case 2048: return Color.FromRgb(237, 194, 46);
                default: return Color.FromRgb(60, 58, 50);
            }
        }

        private void UpdateUI()
        {
            for (int i = 0; i < Size; i++)
                for (int j = 0; j < Size; j++)
                {
                    int value = grid[i, j];
                    cellTexts[i, j].Text = value == 0 ? "" : value.ToString();
                    cells[i, j].Background = new SolidColorBrush(GetColorForValue(value));
                    cellTexts[i, j].Foreground = value <= 4 ? new SolidColorBrush(Color.FromRgb(119, 110, 101)) : new SolidColorBrush(Colors.White);
                    cellTexts[i, j].FontSize = value >= 1000 ? 24 : value >= 100 ? 28 : 32;
                }
        }

        private void UpdateScore()
        {
            ScoreText.Text = score.ToString();
            var animation = new DoubleAnimation { From = 1, To = 1.1, Duration = TimeSpan.FromMilliseconds(150), AutoReverse = true };
            var scaleTransform = new ScaleTransform();
            ScoreText.RenderTransform = scaleTransform;
            scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
            scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
        }

        private void UpdateMoves() => MovesText.Text = moves.ToString();

        private bool MoveLeft()
        {
            bool moved = false;
            for (int i = 0; i < Size; i++)
                for (int j = 1; j < Size; j++)
                    if (grid[i, j] != 0)
                    {
                        int k = j;
                        while (k > 0 && grid[i, k - 1] == 0)
                        {
                            grid[i, k - 1] = grid[i, k];
                            grid[i, k] = 0;
                            k--;
                            moved = true;
                        }
                        if (k > 0 && grid[i, k - 1] == grid[i, k])
                        {
                            int newValue = grid[i, k - 1] * 2;
                            grid[i, k - 1] = newValue;
                            score += newValue;
                            grid[i, k] = 0;
                            moved = true;
                            UpdateScore();
                            if (newValue > maxTile) maxTile = newValue;
                            var animation = new DoubleAnimation { From = 1, To = 1.2, Duration = TimeSpan.FromMilliseconds(100), AutoReverse = true };
                            cells[i, k - 1].BeginAnimation(ScaleTransform.ScaleXProperty, animation);
                            cells[i, k - 1].BeginAnimation(ScaleTransform.ScaleYProperty, animation);
                        }
                    }
            return moved;
        }

        private bool MoveRight()
        {
            bool moved = false;
            for (int i = 0; i < Size; i++)
                for (int j = Size - 2; j >= 0; j--)
                    if (grid[i, j] != 0)
                    {
                        int k = j;
                        while (k < Size - 1 && grid[i, k + 1] == 0)
                        {
                            grid[i, k + 1] = grid[i, k];
                            grid[i, k] = 0;
                            k++;
                            moved = true;
                        }
                        if (k < Size - 1 && grid[i, k + 1] == grid[i, k])
                        {
                            int newValue = grid[i, k + 1] * 2;
                            grid[i, k + 1] = newValue;
                            score += newValue;
                            grid[i, k] = 0;
                            moved = true;
                            UpdateScore();
                            if (newValue > maxTile) maxTile = newValue;
                            var animation = new DoubleAnimation { From = 1, To = 1.2, Duration = TimeSpan.FromMilliseconds(100), AutoReverse = true };
                            cells[i, k + 1].BeginAnimation(ScaleTransform.ScaleXProperty, animation);
                            cells[i, k + 1].BeginAnimation(ScaleTransform.ScaleYProperty, animation);
                        }
                    }
            return moved;
        }

        private bool MoveUp()
        {
            bool moved = false;
            for (int j = 0; j < Size; j++)
                for (int i = 1; i < Size; i++)
                    if (grid[i, j] != 0)
                    {
                        int k = i;
                        while (k > 0 && grid[k - 1, j] == 0)
                        {
                            grid[k - 1, j] = grid[k, j];
                            grid[k, j] = 0;
                            k--;
                            moved = true;
                        }
                        if (k > 0 && grid[k - 1, j] == grid[k, j])
                        {
                            int newValue = grid[k - 1, j] * 2;
                            grid[k - 1, j] = newValue;
                            score += newValue;
                            grid[k, j] = 0;
                            moved = true;
                            UpdateScore();
                            if (newValue > maxTile) maxTile = newValue;
                            var animation = new DoubleAnimation { From = 1, To = 1.2, Duration = TimeSpan.FromMilliseconds(100), AutoReverse = true };
                            cells[k - 1, j].BeginAnimation(ScaleTransform.ScaleXProperty, animation);
                            cells[k - 1, j].BeginAnimation(ScaleTransform.ScaleYProperty, animation);
                        }
                    }
            return moved;
        }

        private bool MoveDown()
        {
            bool moved = false;
            for (int j = 0; j < Size; j++)
                for (int i = Size - 2; i >= 0; i--)
                    if (grid[i, j] != 0)
                    {
                        int k = i;
                        while (k < Size - 1 && grid[k + 1, j] == 0)
                        {
                            grid[k + 1, j] = grid[k, j];
                            grid[k, j] = 0;
                            k++;
                            moved = true;
                        }
                        if (k < Size - 1 && grid[k + 1, j] == grid[k, j])
                        {
                            int newValue = grid[k + 1, j] * 2;
                            grid[k + 1, j] = newValue;
                            score += newValue;
                            grid[k, j] = 0;
                            moved = true;
                            UpdateScore();
                            if (newValue > maxTile) maxTile = newValue;
                            var animation = new DoubleAnimation { From = 1, To = 1.2, Duration = TimeSpan.FromMilliseconds(100), AutoReverse = true };
                            cells[k + 1, j].BeginAnimation(ScaleTransform.ScaleXProperty, animation);
                            cells[k + 1, j].BeginAnimation(ScaleTransform.ScaleYProperty, animation);
                        }
                    }
            return moved;
        }

        private bool CanMove()
        {
            for (int i = 0; i < Size; i++)
                for (int j = 0; j < Size; j++)
                {
                    if (grid[i, j] == 0) return true;
                    if (i < Size - 1 && grid[i, j] == grid[i + 1, j]) return true;
                    if (j < Size - 1 && grid[i, j] == grid[i, j + 1]) return true;
                }
            return false;
        }

        private bool CheckWin()
        {
            for (int i = 0; i < Size; i++)
                for (int j = 0; j < Size; j++)
                    if (grid[i, j] >= 2048)
                    {
                        var result = MessageBox.Show($"Поздравляем! Вы достигли 2048!\nВаш счёт: {score}\nХотите продолжить игру?", "Победа!", MessageBoxButton.YesNo, MessageBoxImage.Question);
                        return result == MessageBoxResult.No;
                    }
            return false;
        }

        private void SaveGameResult()
        {
            if (score > 0 && db != null)
            {
                int duration = (int)(DateTime.Now - gameStartTime).TotalSeconds;
                db.SaveGameResult(currentUser, score, moves, maxTile, duration, maxTile >= 2048);
            }
        }

        private void LoadHighScores()
        {
            try
            {
                if (db == null) return;
                var topScores = db.GetTopScores(5);
                HighScoresList.Items.Clear();
                if (topScores == null || topScores.Count == 0)
                    HighScoresList.Items.Add("Нет сохранённых рекордов");
                else
                    foreach (var record in topScores)
                        HighScoresList.Items.Add($"{record.Rank}. {record.PlayerName} - {record.Score} очков");
                var stats = db.GetPlayerStats(currentUser);
                PersonalBestText.Text = (stats != null && stats.BestScore > 0) ? stats.BestScore.ToString() : "0";
            }
            catch (Exception ex)
            {
                HighScoresList.Items.Clear();
                HighScoresList.Items.Add($"Ошибка загрузки: {ex.Message}");
                PersonalBestText.Text = "0";
            }
        }

        private async void ProcessMove(Func<bool> move)
        {
            if (!GameGrid.IsEnabled) return;
            GameGrid.IsEnabled = false;
            bool hasMoved = move();
            if (hasMoved)
            {
                moves++;
                UpdateMoves();
                AddNewTile();
                UpdateUI();
                if (!CheckWin() && !CanMove())
                {
                    SaveGameResult();
                    await System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeAsync(() =>
                    {
                        var result = MessageBox.Show($"Игра окончена!\nВаш счёт: {score}\nХодов: {moves}\nМаксимальная плитка: {maxTile}\nНачать новую игру?", "Конец игры", MessageBoxButton.YesNo, MessageBoxImage.Information);
                        if (result == MessageBoxResult.Yes)
                        {
                            SaveGameResult();
                            InitializeGame();
                        }
                        else Close();
                    });
                }
            }
            GameGrid.IsEnabled = true;
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (GameGrid.IsEnabled)
            {
                switch (e.Key)
                {
                    case Key.Left: ProcessMove(MoveLeft); break;
                    case Key.Right: ProcessMove(MoveRight); break;
                    case Key.Up: ProcessMove(MoveUp); break;
                    case Key.Down: ProcessMove(MoveDown); break;
                }
            }
        }

        private void NewGame_Click(object sender, RoutedEventArgs e)
        {
            if (score > 0)
            {
                var result = MessageBox.Show("Сохранить текущую игру в рекорды?", "Сохранение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes) SaveGameResult();
            }
            var animation = new DoubleAnimation { From = 1, To = 0.95, Duration = TimeSpan.FromMilliseconds(100), AutoReverse = true };
            GameGrid.BeginAnimation(OpacityProperty, animation);
            InitializeGame();
            UpdateUI();
        }

        private void ShowStats_Click(object sender, RoutedEventArgs e)
        {
            if (db == null) { MessageBox.Show("База данных недоступна", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); return; }
            var stats = db.GetPlayerStats(currentUser);
            if (stats == null || stats.TotalGames == 0) { MessageBox.Show($"У игрока {currentUser} пока нет сохранённых игр", "Статистика", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            string statsText = $"📊 Статистика игрока {currentUser}\n\n🏆 Лучший счёт: {stats.BestScore}\n🎯 Средний счёт: {stats.AverageScore:F0}\n💎 Макс. плитка: {stats.BestTile}\n🎮 Всего игр: {stats.TotalGames}\n⭐ Побед: {stats.WinCount}\n📈 Общий счёт: {stats.TotalScore}";
            MessageBox.Show(statsText, "Статистика", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Выйти из аккаунта? Несохранённый прогресс будет потерян.", "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                SaveGameResult();
                ShowLoginWindow();
                InitializeGame();
                UpdateUI();
            }
        }

        private void AdminButton_Click(object sender, RoutedEventArgs e)
        {
            // Дополнительная проверка прав (на случай, если кнопка по ошибке стала видимой)
            if (userRole != "owner" && userRole != "admin")
            {
                MessageBox.Show("У вас нет прав доступа к админ-панели.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            AdminWindow adminWin = new AdminWindow(userRole, currentUser);
            adminWin.Owner = this;
            adminWin.ShowDialog();
            LoadHighScores();
        }
    }
}