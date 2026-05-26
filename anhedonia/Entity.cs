using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace anhedonia
{
    public class Entity
    {
        public Rectangle Hitbox;
        public List<string> Textures = new List<string>();
        public int CurrentTexture = 0;
        public string ID = "";
        public List<(Color, string)> Dialogue = new List<(Color, string)>();

        public Entity(Rectangle hitbox, List<string> textures, List<(Color, string)> dialogue, string id)
        {
            Hitbox = hitbox;
            Textures = textures;
            Dialogue = dialogue;
            ID = id;
        }
    }
}
