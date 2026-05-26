using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace anhedonia
{
    public class Phase
    {
        public List<Icosahedron> Icosahedrons { get; private set; }

        public Phase()
        {
            Icosahedrons = new List<Icosahedron>();
        }
    }


    public class BulletPattern
    {
        public List<Phase> Phases { get; private set; } = new List<Phase>();
        private int currentPhaseIndex = 0;

        public void AddPhase(Phase phase)
        {
            Phases.Add(phase);
        }

        public Phase GetCurrentPhase()
        {
            if (Phases.Count > 0 && currentPhaseIndex < Phases.Count)
            {
                return Phases[currentPhaseIndex];
            }
            return null;
        }

        public void NextPhase()
        {
            currentPhaseIndex = (currentPhaseIndex + 1) % Phases.Count;
        }
    }


}
