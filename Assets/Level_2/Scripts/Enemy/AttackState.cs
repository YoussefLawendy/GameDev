//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;

//public class AttackState : BaseState
//{
//    private float moveTimer;
//    private float losePlayerTimer;
//    private float shootTimer;
//    enemy.transform.LookAt(enemy.player.transform.position);

//    public override void Enter()
//    {
//        Debug.Log("Entering Attack State");
//    }
//    public override void Exit()
//    {
//        Debug.Log("Exiting Attack State");
//    }
//    public override void Perform()
//    {
//        if (enemy.CanSeePlayer())
//        {
//            // Reset lose player timer
//            losePlayerTimer = 0f;
//            // Move towards player every 1 second
//            moveTimer += Time.deltaTime;
//            shootTimer += Time.deltaTime;

//            if (shootTimer > enemy.fireRate)
//            {
//                Shoot();

//            }

//            if (moveTimer > Random.Range (3, 7))
//            {
//                enemy.Agent.SetDestination(enemy.transform.position + (Random.insideUnitSphere * 5));
//                moveTimer = 0f;
//            }
//        }
//        else
//        {
//            // Increment lose player timer
//            losePlayerTimer += Time.deltaTime;
//            if (losePlayerTimer > 8f)
//            {
//                // Transition to Patrol State
//                stateMachine.ChangeState(new PatrolState());
//            }
//        }
//    }

//    public void Shoot()
//    {
//        Debug.Log("Pew Pew!");
//        shootTimer = 0f;
//    }

//    void Start()
//    {

//    }

//    void Update()
//    {
//    }
//}






using UnityEngine;

public class AttackState : BaseState
{
    private float moveTimer;
    private float losePlayerTimer;
    private float shootTimer;

    public override void Enter()
    {
        Debug.Log("Entering Attack State");
        moveTimer = 0f;
        shootTimer = 0f;
        losePlayerTimer = 0f;
    }

    public override void Perform()
    {
        if (enemy.CanSeePlayer())
        {
            // Look at player
            enemy.transform.LookAt(enemy.Player.transform.position);

            losePlayerTimer = 0f;
            moveTimer += Time.deltaTime;
            shootTimer += Time.deltaTime;

            if (shootTimer >= enemy.fireRate)
            {
                Shoot();
            }

            if (moveTimer >= Random.Range(3f, 7f))
            {
                Vector3 randomPos =
                    enemy.transform.position + Random.insideUnitSphere * 5f;
                randomPos.y = enemy.transform.position.y;

                enemy.Agent.SetDestination(randomPos);
                moveTimer = 0f;
            }
        }
        else
        {
            losePlayerTimer += Time.deltaTime;
            if (losePlayerTimer >= 8f)
            {
                stateMachine.ChangeState(new PatrolState());
            }
        }
    }

    public override void Exit()
    {
        Debug.Log("Exiting Attack State");
    }

    private void Shoot()
    {

        Transform gunbarrel = enemy.gunBarrel;
        GameObject bullet = GameObject.Instantiate(Resources.Load("Prefabs/Bullet") as GameObject, gunbarrel.position, enemy.transform.rotation);

        Vector3 shootDir = (enemy.Player.transform.position - gunbarrel.transform.position).normalized;

        bullet.GetComponent<Rigidbody>().linearVelocity = Quaternion.AngleAxis(Random.Range(-3f, 3f), Vector3.up) * shootDir * 20;


        Debug.Log("Pew Pew!");
        shootTimer = 0f;
    }
}

