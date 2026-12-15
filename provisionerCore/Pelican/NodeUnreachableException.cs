namespace ProvisionerCore.Pelican;

/// <summary>A node's wings can't be reached: a PC that's off, restarting or still booting its VM.</summary>
public class NodeUnreachableException() : Exception("the node is unreachable");
