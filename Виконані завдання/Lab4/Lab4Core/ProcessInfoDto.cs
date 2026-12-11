using System;
using System.Diagnostics;

namespace Lab4Core
{
    public class ProcessInfoDto
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
        public double MemoryMb { get; init; }
        public string StartTimeText { get; init; } = "Н/Д";
        public string PriorityText { get; init; } = "Н/Д";
        public ProcessPriorityClass? PriorityClass { get; init; }
        public int ThreadCount { get; init; }
    }
}
