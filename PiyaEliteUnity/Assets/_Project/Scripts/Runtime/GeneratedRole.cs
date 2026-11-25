using System;
using System.Collections.Generic;
using UnityEngine;

namespace PiyaElite.Runtime
{
    /// <summary>Role of a generated object that later phases animate or swap (Curtain, Diya, Person, LiftDoor, LiftCar, Chandelier, Art, Sign, Car, Water).</summary>
    public sealed class GeneratedRole : MonoBehaviour
    {
        public string role;
        public List<string> keys = new List<string>();
        public List<string> values = new List<string>();

        public string Get(string key, string fallback = null)
        {
            int i = keys.IndexOf(key);
            return i >= 0 ? values[i] : fallback;
        }

        public void Set(string key, string value)
        {
            int i = keys.IndexOf(key);
            if (i >= 0) values[i] = value; else { keys.Add(key); values.Add(value); }
        }
    }
}
