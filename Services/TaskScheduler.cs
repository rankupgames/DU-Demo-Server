/*
 * Author: Miguel A. Lopez
 * Studio: Rank Up Games LLC
 * 
 * TaskScheduler class handles scheduling and managing recurring tasks that need to be executed at specific times.
 * It uses a singleton pattern to ensure only one scheduler exists and maintains a dictionary of tasks with their timers.
 * Tasks can be enabled/disabled and their execution times can be updated dynamically.
 */

using Microsoft.Extensions.Logging;

namespace Project_DU_Main_Console.Services
{
    /// <summary>
    /// Manages scheduled tasks that run at specific times on a daily basis
    /// </summary>
    public class TaskScheduler : IDisposable
    {
        // Dictionary to store scheduled tasks and their associated timers
        private readonly Dictionary<string, (ScheduledTask Task, Timer Timer)> _scheduledTasks = new();
        private static TaskScheduler? _instance;
        
        /// <summary>
        /// Singleton instance of the TaskScheduler
        /// </summary>
        public static TaskScheduler Instance => _instance ??= new TaskScheduler();

        // Private constructor to enforce singleton pattern
        private TaskScheduler() { }

        /// <summary>
        /// Adds a new task to the scheduler
        /// </summary>
        /// <param name="task">The task to be scheduled</param>
        public static void AddTask(ScheduledTask task)
        {
            if (Instance._scheduledTasks.ContainsKey(task.Name))
            {
                Program.TriggerLog($"Task with name '{task.Name}' already exists", LogLevel.Error);
                return;
            }

            var timer = CreateTimer(task);
            Instance._scheduledTasks.Add(task.Name, (task, timer));
            Program.TriggerLog($"Added scheduled task: {task.Name} at {task.ExecutionTime:hh\\:mm}", LogLevel.Information);
        }

        /// <summary>
        /// Creates a timer for a scheduled task that executes daily at the specified time
        /// </summary>
        /// <param name="task">The task to create a timer for</param>
        /// <returns>A Timer configured to execute the task daily</returns>
        private static Timer CreateTimer(ScheduledTask task)
        {
            var now = DateTime.Now;
            var nextRun = now.Date.Add(task.ExecutionTime);
            
            // If the time has already passed today, schedule for tomorrow
            if (now > nextRun)
            {
                nextRun = nextRun.AddDays(1);
            }

            var firstInterval = nextRun - now;
            var timer = new Timer(async _ =>
            {
                try
                {
                    if (task.IsEnabled)
                    {
                        await task.Action();
                        Program.TriggerLog($"Executed scheduled task: {task.Name}", LogLevel.Information);
                    }
                }
                catch (Exception ex)
                {
                    Program.TriggerLog($"Error executing scheduled task {task.Name}: {ex.Message}", LogLevel.Error);
                }
            }, null, firstInterval, TimeSpan.FromDays(1));

            return timer;
        }

        /// <summary>
        /// Disables a scheduled task by name
        /// </summary>
        /// <param name="taskName">Name of the task to disable</param>
        public void DisableTask(string taskName)
        {
            if (_scheduledTasks.TryGetValue(taskName, out var taskInfo))
            {
                taskInfo.Task.IsEnabled = false;
                Program.TriggerLog($"Disabled scheduled task: {taskName}", LogLevel.Information);
            }
        }

        /// <summary>
        /// Enables a scheduled task by name
        /// </summary>
        /// <param name="taskName">Name of the task to enable</param>
        public void EnableTask(string taskName)
        {
            if (_scheduledTasks.TryGetValue(taskName, out var taskInfo))
            {
                taskInfo.Task.IsEnabled = true;
                Program.TriggerLog($"Enabled scheduled task: {taskName}", LogLevel.Information);
            }
        }

        /// <summary>
        /// Updates the execution time of a scheduled task
        /// </summary>
        /// <param name="taskName">Name of the task to update</param>
        /// <param name="newTime">New execution time for the task</param>
        public void UpdateTaskTime(string taskName, TimeSpan newTime)
        {
            if (_scheduledTasks.TryGetValue(taskName, out var taskInfo))
            {
                taskInfo.Timer.Dispose();
                taskInfo.Task.ExecutionTime = newTime;
                var newTimer = CreateTimer(taskInfo.Task);
                _scheduledTasks[taskName] = (taskInfo.Task, newTimer);
                
                Program.TriggerLog($"Updated scheduled task: {taskName} to {newTime:hh\\:mm}", LogLevel.Information);
            }
        }

        /// <summary>
        /// Disposes all timers and clears the scheduled tasks
        /// </summary>
        public void Dispose()
        {
            foreach (var (_, timer) in _scheduledTasks.Values)
            {
                timer.Dispose();
            }
            _scheduledTasks.Clear();
        }
    }
} 