using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Timers;
using Microsoft.Win32;

namespace PCOptimizer.Core.Services
{
    public class GameBoosterService
    {
        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr proc, int min, int max);

        public event EventHandler<string> StatusChanged;
        public event EventHandler<string> GameDetected;

        private Timer _detectionTimer;
        private bool _isEnabled = false;
        private string _currentGame = null;
        private bool _boostActive = false;

        // Popular game process names
        private readonly string[] _gameProcessNames = new[]
        {
            // Action/FPS
            "GTA5", "GTAV", "RDR2", "csgo", "cs2", "valorant-win64-shipping",
            "FortniteClient-Win64-Shipping", "r5apex", "modernwarfare", "warzone",
            "overwatch", "overwatch2", "cod", "bf2042", "pubg", "tarkov",
            
            // RPG/Adventure
            "witcher3", "cyberpunk2077", "eldenring", "skyrim", "fallout4",
            "starfield", "borderlands3", "assassinscreed",
            
            // Strategy/Simulation
            "civilization", "cities", "factorio", "rimworld", "satisfactory",
            
            // Popular
            "leagueoflegends", "dota2", "rocketleague", "minecraft",
            "roblox", "genshin", "honkai", "warframe"
        };

        private readonly string[] _processesToKill = new[]
        {
            "chrome", "firefox", "msedge", "opera", "brave",
            "discord", "spotify", "steam", // Don't kill Steam if game is from Steam
            "epicgameslauncher", "uplay", "origin", "battle.net",
            "slack", "teams", "skype", "zoom"
        };

        private List<string> _killedProcesses = new List<string>();
        private bool _originalAnimationState;

        public bool IsEnabled => _isEnabled;
        public bool IsGameRunning => !string.IsNullOrEmpty(_currentGame);

        /// <summary>
        /// Start game detection and auto-boost
        /// </summary>
        public void Start()
        {
            if (_isEnabled) return;

            _detectionTimer = new Timer(3000); // Check every 3 seconds
            _detectionTimer.Elapsed += DetectGames;
            _detectionTimer.AutoReset = true;
            _detectionTimer.Start();

            _isEnabled = true;
            StatusChanged?.Invoke(this, "🎮 Game Booster enabled - monitoring for games...");
        }

        /// <summary>
        /// Stop game detection
        /// </summary>
        public void Stop()
        {
            _detectionTimer?.Stop();
            _detectionTimer?.Dispose();
            _detectionTimer = null;

            if (_boostActive)
            {
                DeactivateBoost();
            }

            _isEnabled = false;
            StatusChanged?.Invoke(this, "Game Booster disabled");
        }

        /// <summary>
        /// Manually boost a specific game
        /// </summary>
        public async Task<bool> BoostGameAsync(string processName)
        {
            try
            {
                var processes = Process.GetProcessesByName(processName);
                if (!processes.Any())
                {
                    StatusChanged?.Invoke(this, $"⚠️ Game process '{processName}' not found");
                    return false;
                }

                await ActivateBoostAsync(processes.First());
                return true;
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"⚠️ Boost failed: {ex.Message}");
                return false;
            }
        }

        private void DetectGames(object sender, ElapsedEventArgs e)
        {
            var runningGames = Process.GetProcesses()
                .Where(p => _gameProcessNames.Any(game =>
                    p.ProcessName.Contains(game, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (runningGames.Any() && !_boostActive)
            {
                var game = runningGames.First();
                _currentGame = game.ProcessName;
                GameDetected?.Invoke(this, _currentGame);
                _ = ActivateBoostAsync(game);
            }
            else if (!runningGames.Any() && _boostActive)
            {
                DeactivateBoost();
            }
        }

        private async Task ActivateBoostAsync(Process gameProcess)
        {
            if (_boostActive) return;

            _boostActive = true;
            StatusChanged?.Invoke(this, $"🚀 Boosting {gameProcess.ProcessName}...");

            await Task.Run(() =>
            {
                try
                {
                    // Step 1: Increase game priority
                    SetGamePriority(gameProcess);

                    // Step 2: Kill background processes
                    KillBackgroundProcesses(gameProcess);

                    // Step 3: Clear RAM
                    ClearSystemMemory();

                    // Step 4: Disable Windows animations
                    DisableAnimations();

                    // Step 5: Optimize game process
                    OptimizeGameProcess(gameProcess);

                    StatusChanged?.Invoke(this, $"✅ {gameProcess.ProcessName} optimized! FPS should improve.");
                }
                catch (Exception ex)
                {
                    StatusChanged?.Invoke(this, $"⚠️ Boost error: {ex.Message}");
                }
            });
        }

        private void DeactivateBoost()
        {
            _boostActive = false;
            _currentGame = null;

            StatusChanged?.Invoke(this, "🔄 Restoring normal settings...");

            // Restore Windows animations
            RestoreAnimations();

            // Clear killed process list
            _killedProcesses.Clear();

            StatusChanged?.Invoke(this, "✅ Normal mode restored");
        }

        private void SetGamePriority(Process game)
        {
            try
            {
                game.PriorityClass = ProcessPriorityClass.High;
                game.ProcessorAffinity = (IntPtr)(Math.Pow(2, Environment.ProcessorCount) - 1);
                StatusChanged?.Invoke(this, $"✓ Set {game.ProcessName} to High priority");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"⚠️ Priority error: {ex.Message}");
            }
        }

        private void KillBackgroundProcesses(Process gameProcess)
        {
            int killed = 0;

            foreach (var processName in _processesToKill)
            {
                try
                {
                    // Don't kill Steam if game is from Steam
                    if (processName == "steam" && IsGameFromSteam(gameProcess))
                        continue;

                    var processes = Process.GetProcessesByName(processName);
                    foreach (var proc in processes)
                    {
                        try
                        {
                            _killedProcesses.Add(proc.ProcessName);
                            proc.Kill();
                            killed++;
                        }
                        catch { }
                    }
                }
                catch { }
            }

            if (killed > 0)
                StatusChanged?.Invoke(this, $"✓ Closed {killed} background apps");
        }

        private void ClearSystemMemory()
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();

                // Clear working sets
                var processes = Process.GetProcesses();
                foreach (var process in processes)
                {
                    try
                    {
                        SetProcessWorkingSetSize(process.Handle, -1, -1);
                    }
                    catch { }
                }

                StatusChanged?.Invoke(this, "✓ RAM optimized");
            }
            catch { }
        }

        private void DisableAnimations()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Control Panel\Desktop\WindowMetrics", true);

                if (key != null)
                {
                    _originalAnimationState = key.GetValue("MinAnimate")?.ToString() == "1";
                    key.SetValue("MinAnimate", "0");
                    StatusChanged?.Invoke(this, "✓ Disabled Windows animations");
                }
            }
            catch { }
        }

        private void RestoreAnimations()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Control Panel\Desktop\WindowMetrics", true);

                key?.SetValue("MinAnimate", _originalAnimationState ? "1" : "0");
            }
            catch { }
        }

        private void OptimizeGameProcess(Process game)
        {
            try
            {
                // Set CPU affinity to all cores
                game.ProcessorAffinity = (IntPtr)(Math.Pow(2, Environment.ProcessorCount) - 1);

                // Minimize working set
                SetProcessWorkingSetSize(game.Handle, -1, -1);

                StatusChanged?.Invoke(this, "✓ Game process optimized");
            }
            catch { }
        }

        private bool IsGameFromSteam(Process game)
        {
            try
            {
                var path = game.MainModule?.FileName ?? "";
                return path.Contains("steam", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Get list of currently running games
        /// </summary>
        public List<string> GetRunningGames()
        {
            return Process.GetProcesses()
                .Where(p => _gameProcessNames.Any(game =>
                    p.ProcessName.Contains(game, StringComparison.OrdinalIgnoreCase)))
                .Select(p => p.ProcessName)
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// Get game optimization recommendations
        /// </summary>
        public Dictionary<string, bool> GetOptimizationStatus()
        {
            return new Dictionary<string, bool>
            {
                ["Game Booster Active"] = _boostActive,
                ["Game Detected"] = !string.IsNullOrEmpty(_currentGame),
                ["Background Apps Closed"] = _killedProcesses.Any(),
                ["Animations Disabled"] = !_originalAnimationState,
                ["High Priority Set"] = _boostActive
            };
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
