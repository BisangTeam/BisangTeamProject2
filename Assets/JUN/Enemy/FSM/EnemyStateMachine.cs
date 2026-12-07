using System.Collections.Generic;

namespace Jun.Enemies
{
    public class EnemyStateMachine
    {
        private Dictionary<MonsterFSM.State, EnemyState> stateDict = new();
        private MonsterFSM _enemyBase;

        public EnemyState CurrentState { get; private set; }
        public MonsterFSM.State CurrentType { get; private set; }

        public void Initialize(MonsterFSM.State startState, MonsterFSM enemy)
        {
            _enemyBase = enemy;
            ChangeState(startState);
        }

        public void AddState(MonsterFSM.State stateType, EnemyState state)
        {
            stateDict.Add(stateType, state);
        }

        public void ChangeState(MonsterFSM.State stateType)
        {
            MonsterFSM.State before = CurrentType;

            if (CurrentState != null)
                CurrentState.Exit();
            CurrentType = stateType;
            CurrentState = stateDict[stateType];
            CurrentState.Enter();

            if (before != stateType)
                _enemyBase.StateChanged?.Invoke(before, stateType);
        }
    }
}
