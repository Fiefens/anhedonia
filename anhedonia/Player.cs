using Microsoft.Xna.Framework;

using System.Collections.Generic;

namespace anhedonia
{
    public class Player
    {
        public Point Position = new Point(0, 0); // Starting point

        public int Speed = 2;

        public List<(Color, string)> UnseenDialogue = new List<(Color, string)>();


        public int HurtCycles = 0;

        public int CurrentChar = 0;

        public enum Direction
        {
            West = 0,  // row 1
            East = 1,  // row 2
            South = 2, // row 3
            North = 3  // row 4
        }
        public Direction Facing = Direction.South;

        public int CurrentFrameIndex = 0;
        public float AnimationTimer = 0f;
        public bool IsMoving = false;
    }
}
