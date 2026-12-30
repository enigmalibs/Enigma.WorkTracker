namespace Enigma.WorkTracker.Assistant.Cli;

/// <summary>Starts child processes.</summary>
public interface IProcessRunner
{
    IRunningProcess Start(ProcessSpec spec);
}
