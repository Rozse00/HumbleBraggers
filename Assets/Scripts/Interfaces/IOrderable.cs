using UnityEngine;

public interface IOrderable
{
    bool CanReceiveOrder { get; } // Checks if the agent can receive orders currently

    bool ReceiveOrder(float priority); // Asks agent to act sooner based on a priority scale of 0 - 1, return true is the agent accepts
}
