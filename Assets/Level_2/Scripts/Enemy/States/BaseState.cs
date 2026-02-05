public abstract class BaseState
{
    //Will include Instance of Enemy Class and Statemachine Class
    public Enemy enemy;
    public StateMachine stateMachine;


    //protected Enemy enemy;
    //public BaseState(Enemy enemy)
    //{
    //    this.enemy = enemy;
    //}
    public abstract void Enter();
    public abstract void Perform();
    public abstract void Exit();
}