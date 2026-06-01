namespace Project_DU_Main_Console.Services
{
    /// <summary>
    /// Represents a scheduled task that can be executed at a specific time
    /// </summary>
    public class ScheduledTask
    {
        /// <summary>
        /// The name of the scheduled task
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The time when the task should be executed
        /// </summary>
        public TimeSpan ExecutionTime { get; set; }

        /// <summary>
        /// The action to execute when the scheduled time is reached
        /// </summary>
        public Func<Task> Action { get; set; }

        /// <summary>
        /// Whether the scheduled task is enabled and should be executed
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// Creates a new scheduled task
        /// </summary>
        /// <param name="name">The name of the task</param>
        /// <param name="executionTime">The time when the task should execute</param>
        /// <param name="action">The action to execute</param>
        public ScheduledTask(string name, TimeSpan executionTime, Func<Task> action)
        {
            Name = name;
            ExecutionTime = executionTime;
            Action = action;
            IsEnabled = true;
        }
    }
}