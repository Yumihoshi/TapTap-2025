using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Yumihoshi.Player;

public class InjuryFromCollision : MonoBehaviour
{

    public int Damage=1;
    private void Start()
    {
        
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerHealth PH = other.GetComponent<PlayerHealth>();
            PH.TakeDamage(Damage);
        }
    }
    
    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerHealth PH = other.GetComponent<PlayerHealth>();
            PH.TakeDamage(Damage);
        }
    }
    
    private void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            PlayerHealth ph = other.gameObject.GetComponent<PlayerHealth>();
            ph.TakeDamage(Damage);
        }
    }
}
