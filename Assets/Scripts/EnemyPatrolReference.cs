using UnityEngine;

[System.Serializable]
public sealed class EnemyPatrolReference : MonoBehaviour
{
    [SerializeField] private EnemyAgent enemyAgent;
    [SerializeField] private LineRenderer patrolRange;

    public EnemyAgent EnemyAgent => enemyAgent;
    public LineRenderer PatrolRange => patrolRange;
}
