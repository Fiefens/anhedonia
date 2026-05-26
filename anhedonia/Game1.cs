using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;

namespace anhedonia
{
    public class Game1 : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        public static string contentPath = Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.Parent.FullName, "Content");
        private Entity hoveredEntity = null;
        private float rotatingIcoAlpha = 0f;

        private float endingFadeAlpha = 0f;
        private bool isFadingToWhite = false;
        private float fadeSpeed = 0.5f; // controls fade duration


        private bool tttick = true;
        private bool hasStartedMusic = false;
        private Icosahedron redTrophy;
        private Icosahedron greenTrophy;
        private Icosahedron blueTrophy;

        private float phaseTimer = 0f;  // Timer to track time since last phase activation
        private const float PhaseInterval = 5f;  // Time interval (in seconds) between phase activations
        public static List<Phase> activePhases = new List<Phase>();  // Static list to store active phases

        public static Dictionary<string, BulletPattern> BulletPatterns = new Dictionary<string, BulletPattern>();
        private bool showMap = false;

        private float magentaFlashTimer = 0f;
        private float returnToJunctionTimer = 0f; // Total time remaining for the message
        private float returnToJunctionAlpha = 0f; // Current fade alpha

        private float jFlashTimer = 0f;
        private const float jFlashDuration = 0.5f; // half a second black flash



        public static string RedTriggerID = "4cab30e6-543c-4cd7-921a-30426b95b101";
        public static string GreenTriggerID = "d1fb1b88-9144-40bb-91b9-b0cfe01bbd5e";
        public static string BlueTriggerID = "5e9af36f-3897-4adc-8065-768739cada5a";
        private Entity lastInteractedEntity = null;

        public static bool GreenTriggered = false;
        public static bool RedTriggered = false;
        public static bool BlueTriggered = false;

        public static bool RedWon = false;
        public static bool GreenWon = false;
        public static bool BlueWon = false;

        private Icosahedron rotatingPlayerIco;

        public static Rectangle PlayerHitbox;


        public static BulletPattern LoadBulletPattern(string filePath)
        {
            BulletPattern pattern = new BulletPattern();

            static Phase ParsePhaseJson(dynamic data)
            {
                Phase phase = new Phase();

                foreach (var icosahedronData in data.Icosahedrons)
                {
                    Color color = Color.FromNonPremultiplied(
                        (int)icosahedronData.Color.R,
                        (int)icosahedronData.Color.G,
                        (int)icosahedronData.Color.B,
                        (int)icosahedronData.Color.A
                    );

                    Vector2 offsetPosition = new Vector2(
                        (float)icosahedronData.Position.X,
                        (float)icosahedronData.Position.Y
                    );

                    Vector2 velocity = new Vector2(
                        (float)icosahedronData.Velocity.X,
                        (float)icosahedronData.Velocity.Y
                    );

                    Icosahedron icosahedron = new Icosahedron(
                        new Vector2(GamePlayer.Position.X + offsetPosition.X, GamePlayer.Position.Y + offsetPosition.Y),
                        20,
                        color,
                        0
                    );
                    icosahedron.Velocity = velocity;

                    phase.Icosahedrons.Add(icosahedron);
                }

                return phase;
            }



            string json = File.ReadAllText(Path.Combine(contentPath, filePath));
            dynamic dataArray = JsonConvert.DeserializeObject(json);

            foreach (var phaseData in dataArray)
            {
                Phase phase = ParsePhaseJson(phaseData);
                if (phase.Icosahedrons.Count > 0)
                {
                    pattern.AddPhase(phase);
                }
            }


            return pattern;
        }


        // Method to activate a bullet pattern, adding all phases to the activePhases list
        public static void ActivateBulletPattern(string patternKey)
        {
            // Ensure the pattern exists in the dictionary
            if (BulletPatterns.ContainsKey(patternKey))
            {
                BulletPattern pattern = BulletPatterns[patternKey];

                // Add all phases from the bullet pattern to the activePhases list
                foreach (var phase in pattern.Phases)
                {
                    activePhases.Add(phase);
                }
            }
            else
            {
                Console.WriteLine($"Bullet pattern with key '{patternKey}' not found.");
            }
        }


        public static void TriggerPhase(Phase phase)
        {
            foreach (var icosahedronData in phase.Icosahedrons)
            {
                int Adj = 3;

                Vector2 bulletPosition = GamePlayer.Position.ToVector2() + icosahedronData.Position * Adj;
                var bullet = new Icosahedron(bulletPosition, 20, icosahedronData.Color, 0);

                bullet.Velocity = icosahedronData.Velocity * 5;

                bullet.UpdateVisibleTriangles();
                Game1.Bullets.Add(bullet);
            }
        }



        // Method to add new phases to the active list (can be called even while other phases are being triggered)
        public static void AddPhasesToActiveList(BulletPattern pattern)
        {
            foreach (var phase in pattern.Phases)
            {
                activePhases.Add(phase);
            }
        }

        public Texture2D BKG; private Dictionary<string, Texture2D> _textures;
        public Texture2D Title; 

        public List<Entity> Entities = new List<Entity>();

        private KeyboardState _previousKeyboardState;
        private MouseState prevMouseState; private List<Song> playlist;

        public SoundEffect lauf;
        public SoundEffect dst;
        public SoundEffect tick;

        private int currentSongIndex = 0;

        public SpriteFont Shibafont;
        BasicEffect basicEffect;

        private float backgroundAlpha = 1.0f;
        private float backgroundAlphaTarget = 1.0f;
        private float backgroundAlphaChangeSpeed = 0.001f;
        private bool fadingUp = false;
        public static Random rng = new Random();


        public float TitleTransparency = 1.0f;


        public static List<Icosahedron> Bullets = new List<Icosahedron>();

        public float showframes = 255;

        private float f7HoldTimer = 0f;
        private const float F7HoldThreshold = 5f; // seconds


        public static string[] textureNames = new string[]
        {
    "awesomebucket", "bill", "bkg", "depressing_left", "depressing_right",
    "emotional_left", "emotional_right", "family", "list",
    "mail", "medicine", "older", "organs", "others",
    "pragmatic_left", "pragmatic_right", "recording", "symptoms", "tests", "tile", "letter"
        };

        public string currentlySelectingTexture = "bill";
        private int scrollWheelValueLastFrame = 0;

        private void SaveEntitiesToFile()
        {
            List<string> lines = new List<string>();

            foreach (Entity entity in Entities)
            {
                Rectangle r = entity.Hitbox;
                string textureName = entity.Textures.FirstOrDefault() ?? "unknown";
                string id = entity.ID;

                string texturesPart = $"({string.Join(",", entity.Textures)})";

                string dialoguePart = "(" + string.Join("|",
                    entity.Dialogue.Select(d => $"{d.Item1.R},{d.Item1.G},{d.Item1.B}:{d.Item2.Replace("|", "").Replace(":", "")}")
                ) + ")";

                string line = $"/{r.X}/{r.Y}/{r.Width}/{r.Height}/{texturesPart}/{dialoguePart}/{id}";
                lines.Add(line);
            }

            File.WriteAllLines(Path.Combine(contentPath, "data.txt"), lines);
        }


        int frame = 0;
        int frameselapsed = 0;

        public void LoadEntitiesFromFile()
        {
            string contentPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "data.txt");
            string[] lines = File.ReadAllLines(contentPath);

            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] parts = line.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 7)
                {
                    Console.WriteLine($"Skipping malformed line: {line}");
                    continue;
                }

                int x = int.Parse(parts[0]);
                int y = int.Parse(parts[1]);
                int w = int.Parse(parts[2]);
                int h = int.Parse(parts[3]);

                List<string> textures = ParseList(parts[4]);
                List<(Color, string)> dialogue = ParseDialogue(parts[5]);
                string id = parts[6];

                Rectangle hitbox = new Rectangle(x, y, w, h);
                Entity entity = new Entity(hitbox, textures, dialogue, id);
                Entities.Add(entity);
            }
        }

        private List<(Color, string)> ParseDialogue(string raw)
        {
            var result = new List<(Color, string)>();

            if (string.IsNullOrWhiteSpace(raw) || raw.Length < 2)
                return result;

            string inner = raw.Substring(1, raw.Length - 2); // remove ( )
            string[] parts = inner.Split('|');

            foreach (var part in parts)
            {
                if (string.IsNullOrWhiteSpace(part)) continue;

                var split = part.Split(':');
                if (split.Length != 2) continue;

                var colorParts = split[0].Split(',');
                if (colorParts.Length != 3) continue;

                if (int.TryParse(colorParts[0], out int r) &&
                    int.TryParse(colorParts[1], out int g) &&
                    int.TryParse(colorParts[2], out int b))
                {
                    Color color = new Color(r, g, b);
                    result.Add((color, split[1]));
                }
            }

            return result;
        }

        /// <summary>
        /// Parses a list from a string in format (a,b,c)
        /// </summary>
        private List<string> ParseList(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Length < 2)
                return new List<string>();

            string inner = raw.Substring(1, raw.Length - 2); // remove surrounding ()
            return inner.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
        }


        const int gridWidth = 72;
        const int gridHeight = 97;
        public static Player GamePlayer;

        bool IsBuildingMode = false;

        Texture2D _spriteSheet;
        Texture2D HurtT;
        int tileColumns = 4;
        int tileRows = 3;

        int[,] tileMap; // to store indices of textures

        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
        }
        private Texture2D _whitePixel;


        bool ActualStarted = false;

        protected override void Initialize()
        {
            GamePlayer = new Player();
            rotatingPlayerIco = new Icosahedron(GamePlayer.Position.ToVector2(), 8, Color.Magenta, 0.0f);
            rotatingPlayerIco.InitializeGeometry();

            redTrophy = new Icosahedron(new Vector2(30, 30), 10, Color.Red, 0);
            greenTrophy = new Icosahedron(new Vector2(80, 30), 10, Color.Green, 0);
            blueTrophy = new Icosahedron(new Vector2(130, 30), 10, Color.Blue, 0);

            // Precompute geometry
            redTrophy.InitializeGeometry();
            greenTrophy.InitializeGeometry();
            blueTrophy.InitializeGeometry();


            base.Initialize();
        }


        public void ActualStart()
        {
            LoadEntitiesFromFile();

            // Spawn 12 bullets in a circle
            int count = 12;
            float speed = 1.5f;
            float radius = 0; // spawn radius (optional)

            for (int i = 0; i < count; i++)
            {
                float angle = MathHelper.TwoPi * i / count;
                Vector2 direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));

                Vector2 position = direction * radius;
                Vector2 velocity = direction * speed;

                var bullet = new Icosahedron(position, 23, Color.White, 0.3f); // smaller size to prevent overlap
                bullet.Velocity = velocity * 1.5f;
                Game1.Bullets.Add(bullet);
            }
        }


        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _spriteSheet = Content.Load<Texture2D>("spritesheet");
            HurtT = Content.Load<Texture2D>("hurt");
            BKG = Content.Load<Texture2D>("bkg");
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _whitePixel = new Texture2D(GraphicsDevice, 1, 1);
            _whitePixel.SetData(new[] { Color.White });

            lauf = Content.Load<SoundEffect>("lauf");
            dst = Content.Load<SoundEffect>("disrupt");

            Title = Content.Load<Texture2D>("title");


            BulletPatterns.Add("part1", LoadBulletPattern("bulletpatterns/part1.json"));
            BulletPatterns.Add("part2", LoadBulletPattern("bulletpatterns/part2.json"));
            BulletPatterns.Add("part3", LoadBulletPattern("bulletpatterns/part3.json"));


            Shibafont = Content.Load<SpriteFont>("shibafont");

            string rawData = File.ReadAllText(Path.Combine(contentPath, "data.txt"));

            _textures = new Dictionary<string, Texture2D>();

            foreach (string name in textureNames)
            {
                _textures[name] = Content.Load<Texture2D>(name);
            }

            basicEffect = new BasicEffect(GraphicsDevice)
            {
                VertexColorEnabled = true,
                Projection = Matrix.CreateOrthographicOffCenter(
        0, GraphicsDevice.Viewport.Width,
        GraphicsDevice.Viewport.Height, 0,
        0, 1),
                View = Matrix.Identity,
                World = Matrix.Identity
            };


            playlist = new List<Song>
                {
                    Content.Load<Song>("imlost"),
                    Content.Load<Song>("escapingthereality"),
                    Content.Load<Song>("poisoned")
                };

            // Start the first song
            MediaPlayer.IsRepeating = false;
            MediaPlayer.Volume = 0.2f;


        }

        const int scaledTileSize = 24 * 4;  // result: 96 pixels


        protected override void Update(GameTime gameTime)
        {
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            PlayerHitbox = new Rectangle(
    (int)(GamePlayer.Position.X - 7),
    (int)(GamePlayer.Position.Y - 7),
    14,
    14
);



            if (!ActualStarted && Keyboard.GetState().IsKeyDown(Keys.Space))
            {
                ActualStart();
                ActualStarted = true;
            }

            if (rotatingPlayerIco != null)
            {
                rotatingPlayerIco.Position = GamePlayer.Position.ToVector2(); // Follow player
                rotatingPlayerIco.Pitch += 0.01f;
                rotatingPlayerIco.Yaw += 0.05f;
                rotatingPlayerIco.Roll += 0.01f;
                rotatingPlayerIco.UpdateVisibleTriangles();

                rotatingPlayerIco.Pitch %= MathHelper.TwoPi;
                rotatingPlayerIco.Yaw %= MathHelper.TwoPi;
                rotatingPlayerIco.Roll %= MathHelper.TwoPi;

                // Smoothly fade in/out depending on bullet existence
                float targetAlpha = Game1.Bullets.Count > 0 ? 1f : 0f;
                float fadeSpeed = 2.5f * (float)gameTime.ElapsedGameTime.TotalSeconds;

                if (rotatingIcoAlpha < targetAlpha)
                    rotatingIcoAlpha = Math.Min(rotatingIcoAlpha + fadeSpeed, targetAlpha);
                else if (rotatingIcoAlpha > targetAlpha)
                    rotatingIcoAlpha = Math.Max(rotatingIcoAlpha - fadeSpeed, targetAlpha);

            }

            // === Check win condition ===
            if (RedWon && GreenWon && BlueWon && Game1.Bullets.Count == 0 && !isFadingToWhite)
            {
                isFadingToWhite = true;
            }

            // === Fade out logic ===
            if (isFadingToWhite)
            {
                endingFadeAlpha += (float)gameTime.ElapsedGameTime.TotalSeconds * fadeSpeed;
                if (endingFadeAlpha >= 1f)
                {
                    Exit(); // Quit game
                }
            }


            if (Keyboard.GetState().IsKeyDown(Keys.J) && !_previousKeyboardState.IsKeyDown(Keys.J) && Bullets.Count == 0)
            {
                GamePlayer.Position = new Point(-60, -540);
                jFlashTimer = jFlashDuration;
            }

            if (jFlashTimer > 0f)
            {
                jFlashTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            }


            // Update the phase timer with the time passed since the last frame
            phaseTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Check if 5 seconds have passed (or more)
            if (phaseTimer >= PhaseInterval && activePhases.Count > 0)
            {
                // Trigger the first phase in the list
                Phase phaseToTrigger = activePhases[0];
                TriggerPhase(phaseToTrigger);

                // Remove the triggered phase from the list
                activePhases.RemoveAt(0);

                // Reset the phase timer
                phaseTimer = 0f;
            }




            if (ActualStarted)
            {


                if (Keyboard.GetState().IsKeyDown(Keys.Tab) && !_previousKeyboardState.IsKeyDown(Keys.Tab))
                {
                    showMap = !showMap;
                }



                // Fade alpha toward the current target
                if (fadingUp)
                {
                    backgroundAlpha += backgroundAlphaChangeSpeed;

                    if (backgroundAlpha >= backgroundAlphaTarget)
                    {
                        backgroundAlpha = backgroundAlphaTarget;
                        fadingUp = false;

                        // Pick a new target to fade down to
                        backgroundAlphaTarget = 0.4f + (float)rng.NextDouble() * 0.5f; // Range: 0.4 to 0.9
                    }
                }
                else
                {
                    backgroundAlpha -= backgroundAlphaChangeSpeed;

                    if (backgroundAlpha <= backgroundAlphaTarget)
                    {
                        backgroundAlpha = backgroundAlphaTarget;
                        fadingUp = true;

                        // Pick a new target to fade up to
                        backgroundAlphaTarget = 0.8f + (float)rng.NextDouble() * 0.2f; // Range: 0.8 to 1.0
                    }
                }





                List<Icosahedron> BulletsToRemove = new List<Icosahedron>();

                foreach (var ico in Game1.Bullets)
                {
                    ico.Position += ico.Velocity;
                    ico.UpdateVisibleTriangles();

                    // Spin slowly
                    ico.Pitch += 0.01f;
                    ico.Yaw += 0.05f;
                    ico.Roll += 0.01f;

                    { ico.Size -= ico.ShrinkRate; ico.InitializeGeometry(); }

                    if (ico.Size < 0)
                    {
                        BulletsToRemove.Add(ico);
                    }


                    // Check collision only if the player is not currently hurt
                    if (GamePlayer.HurtCycles == 0 && Game1.PlayerHitbox.Intersects(ico.GetBoundingBox()))
                    {
                        // Check if the bullet is not pure white
                        if (ico.Color.R != 255 || ico.Color.G != 255 || ico.Color.B != 255)
                        {
                            GamePlayer.HurtCycles = 100;
                            dst.Play(1.0f, -0.5f, 0.0f);
                        }
                    }


                    // Screen boundaries
                    Rectangle screenBounds = new Rectangle(
                        0, 0,
                        _graphics.PreferredBackBufferWidth,
                        _graphics.PreferredBackBufferHeight
                    );

                    // Convert bullet world position to screen position
                    Vector2 screenCenter = new Vector2(_graphics.PreferredBackBufferWidth / 2, _graphics.PreferredBackBufferHeight / 2);
                    Vector2 playerPos = GamePlayer.Position.ToVector2();
                    Vector2 bulletScreenPos = screenCenter + (ico.Position - playerPos);

                    // If bullet is offscreen...
                    if (!screenBounds.Contains(bulletScreenPos.ToPoint()))
                    {
                        // Check if it's heading away from player
                        Vector2 toPlayer = playerPos - ico.Position;
                        float dot = Vector2.Dot(Vector2.Normalize(ico.Velocity), Vector2.Normalize(toPlayer));

                        // dot < 0 means more than 90° away (moving away from player)
                        if (dot < 0)
                        {
                            BulletsToRemove.Add(ico);
                        }
                    }



                    // Wrap around after full rotation (2π radians)
                    ico.Pitch %= MathHelper.TwoPi;
                    ico.Yaw %= MathHelper.TwoPi;
                    ico.Roll %= MathHelper.TwoPi;

                }

                foreach (var v in BulletsToRemove)
                {
                    Bullets.Remove(v);
                }

                if (RedTriggered && !RedWon && activePhases.Count == 0)
                {
                    RedWon = true;
                    returnToJunctionTimer = 5f; // message shows for 5 seconds
                }
                if (GreenTriggered && !GreenWon && activePhases.Count == 0)
                {
                    GreenWon = true;
                    returnToJunctionTimer = 5f;
                }
                if (BlueTriggered && !BlueWon && activePhases.Count == 0)
                {
                    BlueWon = true;
                    returnToJunctionTimer = 5f;
                }




                frame += 1;
                if (frame > 99)
                {
                    frame = 0;
                    frameselapsed++;
                }
                if (frame % 10 == 0)
                {
                    foreach (var entity in Entities)
                    {
                        if (entity.Textures.Count > 1)
                        {
                            entity.CurrentTexture = (entity.CurrentTexture + 1) % entity.Textures.Count;
                        }
                    }
                }


                if (!hasStartedMusic && frameselapsed >= 4 && MediaPlayer.State == MediaState.Stopped)
                {
                    MediaPlayer.Play(playlist[currentSongIndex]);
                    hasStartedMusic = true;
                }
                else if (hasStartedMusic && MediaPlayer.State == MediaState.Stopped)
                {
                    currentSongIndex = (currentSongIndex + 1) % playlist.Count;
                    MediaPlayer.Play(playlist[currentSongIndex]);
                }




                if (GamePlayer.UnseenDialogue.Count > 0)
                {
                    // Adjust speed here: 5 frames per character
                    if (frame % 2 == 0)
                    {
                        int totalLength = GamePlayer.UnseenDialogue[0].Item2.Length;
                        if (GamePlayer.CurrentChar < totalLength)
                        {
                            GamePlayer.CurrentChar++;
                            tttick = !tttick;

                            if (tttick)
                            {
                                //tick.Play(1.0f, 0.0f, 0.0f);
                            }
                        }
                    }
                }
                else
                {
                    GamePlayer.CurrentChar = 0;

                    // === Trigger bullet patterns based on last interacted entity ===
                    if (lastInteractedEntity != null)
                    {
                        if (!RedTriggered && lastInteractedEntity.ID == RedTriggerID)
                        {
                            ActivateBulletPattern("part1");
                            RedTriggered = true;
                            lauf.Play(1.0f, -0.5f, 0.0f);

                            var toRemove = Entities
                                .Where(e => e.Textures.Contains("pragmatic_left") || e.Textures.Contains("pragmatic_right"))
                                .ToList();

                            foreach (var e in toRemove)
                                Entities.Remove(e);
                        }
                        else if (!GreenTriggered && lastInteractedEntity.ID == GreenTriggerID)
                        {
                            ActivateBulletPattern("part2");
                            GreenTriggered = true;
                            lauf.Play(1.0f, 0.0f, 0.0f);

                            var toRemove = Entities
                                .Where(e => e.Textures.Contains("emotional_left") || e.Textures.Contains("emotional_right"))
                                .ToList();

                            foreach (var e in toRemove)
                                Entities.Remove(e);
                        }
                        else if (!BlueTriggered && lastInteractedEntity.ID == BlueTriggerID)
                        {
                            ActivateBulletPattern("part3");
                            BlueTriggered = true;
                            lauf.Play(1.0f, 0.5f, 0.0f);

                            var toRemove = Entities
                                .Where(e => e.Textures.Contains("depressing_left") || e.Textures.Contains("depressing_right"))
                                .ToList();

                            foreach (var e in toRemove)
                                Entities.Remove(e);
                        }


                        lastInteractedEntity = null; // Prevent retriggering from old interactions
                    }
                }






                KeyboardState ks = Keyboard.GetState();
                GamePlayer.IsMoving = false;


                if (_previousKeyboardState.IsKeyUp(Keys.X) && ks.IsKeyDown(Keys.X))

                {
                    ActivateBulletPattern("bullet_pattern");
                }


                if (GamePlayer.HurtCycles == 0)
                {

                    // Horizontal movement
                    if (ks.IsKeyDown(Keys.A) || ks.IsKeyDown(Keys.Left) || ks.IsKeyDown(Keys.NumPad4))
                    {
                        GamePlayer.Position.X -= GamePlayer.Speed;
                        GamePlayer.Facing = Player.Direction.West;
                        GamePlayer.IsMoving = true;
                    }
                    else if (ks.IsKeyDown(Keys.D) || ks.IsKeyDown(Keys.Right) || ks.IsKeyDown(Keys.NumPad6))
                    {
                        GamePlayer.Position.X += GamePlayer.Speed;
                        GamePlayer.Facing = Player.Direction.East;
                        GamePlayer.IsMoving = true;
                    }

                    // Vertical movement (only affects position, not facing if horizontal is pressed)
                    if (ks.IsKeyDown(Keys.W) || ks.IsKeyDown(Keys.Up) || ks.IsKeyDown(Keys.NumPad8))
                    {
                        GamePlayer.Position.Y -= GamePlayer.Speed;
                        if (!GamePlayer.IsMoving)  // only change facing if no horizontal movement
                            GamePlayer.Facing = Player.Direction.North;
                        GamePlayer.IsMoving = true;
                    }
                    else if (ks.IsKeyDown(Keys.S) || ks.IsKeyDown(Keys.Down) || ks.IsKeyDown(Keys.NumPad2))
                    {
                        GamePlayer.Position.Y += GamePlayer.Speed;
                        if (!GamePlayer.IsMoving)  // only change facing if no horizontal movement
                            GamePlayer.Facing = Player.Direction.South;
                        GamePlayer.IsMoving = true;
                    }
                }
                else
                {
                    GamePlayer.HurtCycles--;
                }



                if (ks.IsKeyDown(Keys.F7))
                {
                    SaveEntitiesToFile();
                }


                if (ks.IsKeyDown(Keys.LeftShift) || ks.IsKeyDown(Keys.RightShift))
                {
                    GamePlayer.Speed = 4;
                }
                else
                {
                    GamePlayer.Speed = 2;
                }

                if (Keyboard.GetState().IsKeyDown(Keys.Space) && !_previousKeyboardState.IsKeyDown(Keys.Space))
                {
                    // First: handle dialogue progression
                    if (GamePlayer.UnseenDialogue.Count > 0)
                    {
                        // If current line is fully shown, advance to next
                        if (GamePlayer.CurrentChar >= GamePlayer.UnseenDialogue[0].Item2.Length)
                        {
                            GamePlayer.UnseenDialogue.RemoveAt(0);
                            GamePlayer.CurrentChar = 0;
                        }
                        else
                        {
                            // Instantly reveal the rest of the current line
                            GamePlayer.CurrentChar = GamePlayer.UnseenDialogue[0].Item2.Length;
                        }
                    }
                    else
                    {
                        // No current dialogue? Try to find nearby entity
                        Entity nearestWithDialogue = null;
                        float minDistance = float.MaxValue;

                        foreach (var entity in Entities)
                        {
                            if (entity.Dialogue == null || entity.Dialogue.Count == 0)
                                continue;

                            Rectangle playerRect = new Rectangle(
                                (int)GamePlayer.Position.X,
                                (int)GamePlayer.Position.Y,
                                scaledTileSize,
                                scaledTileSize
                            );

                            if (playerRect.Intersects(entity.Hitbox))
                            {
                                nearestWithDialogue = entity;
                                break; // Prioritize direct intersection
                            }
                            else
                            {
                                float distance = Vector2.Distance(
                                    GamePlayer.Position.ToVector2(),
                                    new Vector2(entity.Hitbox.X + entity.Hitbox.Width / 2, entity.Hitbox.Y + entity.Hitbox.Height / 2)
                                );

                                if (distance <= 100 && distance < minDistance)
                                {
                                    nearestWithDialogue = entity;
                                    minDistance = distance;
                                }
                            }
                        }

                        if (nearestWithDialogue != null)
                        {
                            foreach (var line in nearestWithDialogue.Dialogue)
                            {
                                if (!GamePlayer.UnseenDialogue.Contains(line))
                                    GamePlayer.UnseenDialogue.Add(line);
                            }
                            lastInteractedEntity = nearestWithDialogue;

                            GamePlayer.CurrentChar = 0;
                        }
                    }
                }



                MouseState mouseState = Mouse.GetState();

                // Scroll wheel texture selection
                int scrollDelta = mouseState.ScrollWheelValue - scrollWheelValueLastFrame;
                if (scrollDelta != 0)
                {
                    int direction = scrollDelta > 0 ? -1 : 1; // Scrolling up goes backward, down goes forward
                    int currentIndex = Array.IndexOf(textureNames, currentlySelectingTexture);
                    if (currentIndex != -1)
                    {
                        currentIndex = (currentIndex + direction + textureNames.Length) % textureNames.Length;
                        currentlySelectingTexture = textureNames[currentIndex];
                    }
                }
                scrollWheelValueLastFrame = mouseState.ScrollWheelValue;


                {
                    Vector2 screenCenter = new Vector2(_graphics.PreferredBackBufferWidth / 2, _graphics.PreferredBackBufferHeight / 2);
                    Vector2 mouseScreenPos = new Vector2(Mouse.GetState().X, Mouse.GetState().Y);
                    Vector2 playerPixelPos = GamePlayer.Position.ToVector2();
                    Vector2 worldMousePos = playerPixelPos + (mouseScreenPos - screenCenter);

                    hoveredEntity = null;
                    float minDist = float.MaxValue;

                    foreach (var entity in Entities)
                    {
                        if (entity.ID == "tile") continue;

                        Vector2 entityCenter = new Vector2(
                            entity.Hitbox.X + entity.Hitbox.Width / 2,
                            entity.Hitbox.Y + entity.Hitbox.Height / 2
                        );

                        float dist = Vector2.Distance(worldMousePos, entityCenter);

                        if (dist < minDist && dist < 100f) // 100px threshold for hover
                        {
                            hoveredEntity = entity;
                            minDist = dist;
                        }
                    }
                }


                // Animation
                int[] animationSequence = { 0, 1, 2, 1 };
                float frameTime = 0.40f / GamePlayer.Speed;

                if (GamePlayer.IsMoving)
                {
                    GamePlayer.AnimationTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                    if (GamePlayer.AnimationTimer >= frameTime)
                    {
                        GamePlayer.AnimationTimer = 0f;
                        GamePlayer.CurrentFrameIndex = (GamePlayer.CurrentFrameIndex + 1) % animationSequence.Length;
                    }
                }
                else
                {
                    GamePlayer.CurrentFrameIndex = 1;
                    GamePlayer.AnimationTimer = 0f;
                }


                if (returnToJunctionTimer > 0f)
                {
                    returnToJunctionTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;

                    // Fade in for first second
                    if (returnToJunctionTimer > 4f)
                    {
                        returnToJunctionAlpha = MathHelper.Lerp(returnToJunctionAlpha, 1f, 0.1f);
                    }
                    // Fade out for last second
                    else if (returnToJunctionTimer < 1f)
                    {
                        returnToJunctionAlpha = MathHelper.Lerp(returnToJunctionAlpha, 0f, 0.1f);
                    }
                    // Hold at full alpha
                    else
                    {
                        returnToJunctionAlpha = 1f;
                    }
                }
                else
                {
                    returnToJunctionAlpha = 0f;
                }





                KeyboardState currentKeyboard = Keyboard.GetState();
                // === Get current and previous pressed keys ===
                Keys[] currentPressed = currentKeyboard.GetPressedKeys();
                Keys[] prevPressed = _previousKeyboardState.GetPressedKeys();

                // === The required keys ===
                HashSet<Keys> requiredKeys = new HashSet<Keys> { Keys.F1, Keys.F3, Keys.F5 };
                HashSet<Keys> currentSet = new HashSet<Keys>(currentPressed);

                // === Only F1, F3, F5 must be pressed ===
                bool onlyF1F3F5Pressed = currentSet.SetEquals(requiredKeys);

                // === Detect fresh press: one of them was just pressed now ===
                bool f1JustPressed = currentKeyboard.IsKeyDown(Keys.F1) && !_previousKeyboardState.IsKeyDown(Keys.F1);
                bool f3JustPressed = currentKeyboard.IsKeyDown(Keys.F3) && !_previousKeyboardState.IsKeyDown(Keys.F3);
                bool f5JustPressed = currentKeyboard.IsKeyDown(Keys.F5) && !_previousKeyboardState.IsKeyDown(Keys.F5);
                bool oneJustPressed = f1JustPressed || f3JustPressed || f5JustPressed;

                // === Final condition ===
                if (onlyF1F3F5Pressed && oneJustPressed)
                {
                    IsBuildingMode = !IsBuildingMode;
                    Console.WriteLine($"Building Mode: {IsBuildingMode}");
                }

                _previousKeyboardState = currentKeyboard;

                if (Mouse.GetState().LeftButton == ButtonState.Pressed &&
    prevMouseState.LeftButton == ButtonState.Released && IsBuildingMode)
                {
                    if (mouseState.X < 0 || mouseState.X >= _graphics.PreferredBackBufferWidth ||
                        mouseState.Y < 0 || mouseState.Y >= _graphics.PreferredBackBufferHeight)
                    {
                        // Just ignore the click, don't place anything
                    }
                    else
                    {
                        // Proceed with placing the entity
                        Vector2 screenCenter = new Vector2(
                            _graphics.PreferredBackBufferWidth / 2,
                            _graphics.PreferredBackBufferHeight / 2
                        );

                        Vector2 mouseScreenPos = new Vector2(mouseState.X, mouseState.Y);
                        Vector2 playerPixelPos = new Vector2(GamePlayer.Position.X, GamePlayer.Position.Y);
                        Vector2 worldPos = playerPixelPos + (mouseScreenPos - screenCenter);

                        Rectangle hitbox = new Rectangle(
                            (int)(worldPos.X - scaledTileSize / 2),
                            (int)(worldPos.Y - scaledTileSize / 2),
                            scaledTileSize,
                            scaledTileSize
                        );

                        var entity = new Entity(
                            hitbox,
                            new List<string> { currentlySelectingTexture },
                            new List<(Color, string)>(),
                            Guid.NewGuid().ToString()
                        );

                        Entities.Add(entity);
                    }
                }



                if ((Keyboard.GetState().IsKeyDown(Keys.LeftShift) || Keyboard.GetState().IsKeyDown(Keys.RightShift)) &&
    Mouse.GetState().RightButton == ButtonState.Pressed &&
    prevMouseState.RightButton == ButtonState.Released)
                {
                    Vector2 screenCenter = new Vector2(
                        _graphics.PreferredBackBufferWidth / 2,
                        _graphics.PreferredBackBufferHeight / 2
                    );

                    Vector2 mouseScreenPos = new Vector2(Mouse.GetState().X, Mouse.GetState().Y);
                    Vector2 playerPixelPos = GamePlayer.Position.ToVector2();
                    Vector2 worldMousePos = playerPixelPos + (mouseScreenPos - screenCenter);

                    // Find nearest entity to mouse
                    Entity nearest = null;
                    float minDist = float.MaxValue;

                    foreach (var entity in Entities)
                    {
                        Vector2 entityCenter = new Vector2(
                            entity.Hitbox.X + entity.Hitbox.Width / 2,
                            entity.Hitbox.Y + entity.Hitbox.Height / 2
                        );

                        float dist = Vector2.Distance(worldMousePos, entityCenter);

                        if (dist < minDist)
                        {
                            minDist = dist;
                            nearest = entity;
                        }
                    }

                    // Delete if one is close enough (you can change threshold, here it's 40 pixels)
                    if (nearest != null && minDist < 40f)
                    {
                        Entities.Remove(nearest);
                        Console.WriteLine($"Deleted entity at distance {minDist}");
                    }
                }



                //trigger bullets



                prevMouseState = mouseState;
            }


            magentaFlashTimer += (float)gameTime.ElapsedGameTime.TotalSeconds * 2f; // 2 = speed



            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            if (ActualStarted)
            {
                TitleTransparency -= 0.01f;
                TitleTransparency = Math.Max(0f, Math.Min(1.0f, TitleTransparency));

                Vector2 playerWorldPos = GamePlayer.Position.ToVector2();
                Vector2 screenCenter = new Vector2(
                    _graphics.PreferredBackBufferWidth / 2,
                    _graphics.PreferredBackBufferHeight / 2
                );

                // === 1. Draw Background ===
                _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                _spriteBatch.Draw(BKG, new Rectangle(0, 0, _graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight), Color.White * backgroundAlpha);
                _spriteBatch.End();

                // === 2. Draw Entities, Player, Hover Preview ===
                _spriteBatch.Begin(samplerState: SamplerState.PointClamp);

                foreach (Entity entity in Entities)
                {
                    if (entity.Textures.Count == 0) continue;

                    string textureName = entity.Textures[entity.CurrentTexture % entity.Textures.Count];
                    if (!_textures.ContainsKey(textureName)) continue;

                    Texture2D texture = _textures[textureName];
                    Vector2 entityWorldPos = new Vector2(entity.Hitbox.X, entity.Hitbox.Y);
                    Vector2 screenPos = screenCenter + (entityWorldPos - playerWorldPos);

                    Rectangle destination = new Rectangle(
                        (int)screenPos.X,
                        (int)screenPos.Y,
                        entity.Hitbox.Width,
                        entity.Hitbox.Height
                    );

                    _spriteBatch.Draw(texture, destination, Color.White);
                }

                // Hover label
                if (IsBuildingMode && hoveredEntity != null && Shibafont != null)
                {
                    Vector2 entityWorldPos = new Vector2(hoveredEntity.Hitbox.X, hoveredEntity.Hitbox.Y);
                    Vector2 screenPos = screenCenter + (entityWorldPos - playerWorldPos);

                    string label = hoveredEntity.ID;
                    Vector2 textSize = Shibafont.MeasureString(label);

                    _spriteBatch.DrawString(Shibafont, label, screenPos - new Vector2(textSize.X / 2, 20), Color.Yellow);
                }



                if (RedWon)
                {
                    redTrophy.Pitch += 0.01f;
                    redTrophy.Yaw += 0.02f;
                    redTrophy.Roll += 0.015f;
                    redTrophy.UpdateVisibleTriangles();
                }
                if (GreenWon)
                {
                    greenTrophy.Pitch += 0.01f;
                    greenTrophy.Yaw += 0.02f;
                    greenTrophy.Roll += 0.015f;
                    greenTrophy.UpdateVisibleTriangles();
                }
                if (BlueWon)
                {
                    blueTrophy.Pitch += 0.01f;
                    blueTrophy.Yaw += 0.02f;
                    blueTrophy.Roll += 0.015f;
                    blueTrophy.UpdateVisibleTriangles();
                }



                // Player
                int frameColumn = GamePlayer.IsMoving ? new[] { 0, 1, 2, 1 }[GamePlayer.CurrentFrameIndex] : 1;
                int frameRow = (int)GamePlayer.Facing;
                Rectangle source = new Rectangle(frameColumn * 24, frameRow * 24, 24, 24);
                Rectangle dest = new Rectangle(
                    _graphics.PreferredBackBufferWidth / 2 - (scaledTileSize / 2),
                    _graphics.PreferredBackBufferHeight / 2 - (scaledTileSize / 2),
                    scaledTileSize,
                    scaledTileSize
                );


                if(GamePlayer.HurtCycles > 0)
                {
                    _spriteBatch.Draw(HurtT, dest, Color.White);
                }
                else
                {
                    _spriteBatch.Draw(_spriteSheet, dest, source, Color.White);
                }








                // Building preview
                if (IsBuildingMode && _textures.ContainsKey(currentlySelectingTexture))
                {
                    MouseState mouseState = Mouse.GetState();
                    Texture2D texture = _textures[currentlySelectingTexture];
                    Rectangle hoverRect = new Rectangle(
                        mouseState.X - (scaledTileSize / 2),
                        mouseState.Y - (scaledTileSize / 2),
                        scaledTileSize,
                        scaledTileSize
                    );
                    _spriteBatch.Draw(texture, hoverRect, Color.White * 0.5f);
                }

                _spriteBatch.End();

                // === 3. Draw Icosahedrons ===
                GraphicsDevice.DepthStencilState = DepthStencilState.None;
                GraphicsDevice.RasterizerState = RasterizerState.CullNone;

                foreach (var pass in basicEffect.CurrentTechnique.Passes)
                {
                    pass.Apply();

                    foreach (var ico in Game1.Bullets)
                    {
                        foreach (var tri in ico.VisibleTriangles)
                        {
                            Vector2 p0 = screenCenter + (tri.P0 - playerWorldPos);
                            Vector2 p1 = screenCenter + (tri.P1 - playerWorldPos);
                            Vector2 p2 = screenCenter + (tri.P2 - playerWorldPos);


                            VertexPositionColor[] verts = new VertexPositionColor[3]
                            {
            new VertexPositionColor(new Vector3(p0, 0), tri.Color),
            new VertexPositionColor(new Vector3(p1, 0), tri.Color),
            new VertexPositionColor(new Vector3(p2, 0), tri.Color)
                            };

                            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, verts, 0, 1);
                        }
                    }
                }



                // === Draw rotating icosahedron on top of player ===
                if (rotatingPlayerIco != null && rotatingIcoAlpha != 0)
                {
                    float intensity = (MathF.Sin(magentaFlashTimer) + 1f) / 2f;
                    Color flashColor = Color.Lerp(Color.Black, Color.Magenta, intensity);

                    GraphicsDevice.DepthStencilState = DepthStencilState.None;
                    GraphicsDevice.RasterizerState = RasterizerState.CullNone;

                    foreach (var pass in basicEffect.CurrentTechnique.Passes)
                    {
                        pass.Apply();

                        foreach (var tri in rotatingPlayerIco.VisibleTriangles)
                        {
                            Vector2 p0 = screenCenter + (tri.P0 - rotatingPlayerIco.Position);
                            Vector2 p1 = screenCenter + (tri.P1 - rotatingPlayerIco.Position);
                            Vector2 p2 = screenCenter + (tri.P2 - rotatingPlayerIco.Position);

                            Color finalColor = new Color(
                                (flashColor.R * tri.Color.R) / 255,
                                (flashColor.G * tri.Color.G) / 255,
                                (flashColor.B * tri.Color.B) / 255,
                                (byte)(255 * rotatingIcoAlpha)
                            );

                            VertexPositionColor[] verts = new VertexPositionColor[3]
                            {
                new VertexPositionColor(new Vector3(p0, 0), finalColor),
                new VertexPositionColor(new Vector3(p1, 0), finalColor),
                new VertexPositionColor(new Vector3(p2, 0), finalColor),
                            };

                            GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, verts, 0, 1);
                        }
                    }
                }





                // === 3.5 Draw indicators for offscreen bullets ===
                _spriteBatch.Begin(samplerState: SamplerState.PointClamp);

                // Define the screen bounds
                Rectangle screenBounds = new Rectangle(0, 0, _graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight);

                foreach (var bullet in Game1.Bullets)
                {
                    Rectangle worldBox = bullet.GetBoundingBox(); // Get bounding box in world space

                    // Convert world position to screen space
                    Vector2 screenTopLeft = new Vector2(worldBox.X, worldBox.Y) - playerWorldPos + screenCenter;

                    Rectangle screenBox = new Rectangle(
                        (int)screenTopLeft.X,
                        (int)screenTopLeft.Y,
                        worldBox.Width,
                        worldBox.Height
                    );

                    //_spriteBatch.Draw(_whitePixel, screenBox, Color.Red * 0.2f);
                }




                float orbitRadius = 80f; // how far the indicator dot orbits around the player

                foreach (var bullet in Game1.Bullets)
                {
                    Vector2 bulletScreenPos = screenCenter + (bullet.Position - playerWorldPos);

                    if (!screenBounds.Contains(bulletScreenPos.ToPoint()))
                    {
                        // Compute direction from player to bullet
                        Vector2 toBullet = Vector2.Normalize(bullet.Position - playerWorldPos);

                        // Compute orbiting dot position around the player
                        Vector2 indicatorPos = screenCenter + toBullet * orbitRadius;

                        Rectangle dotRect = new Rectangle((int)indicatorPos.X - 2, (int)indicatorPos.Y - 2, 4, 4);
                        _spriteBatch.Draw(_whitePixel, dotRect, Color.Red);
                    }
                }
                if (returnToJunctionAlpha > 0f)
                {
                    _spriteBatch.DrawString(
                        Shibafont,
                        "press j to return to the junction",
                        new Vector2(0, _graphics.PreferredBackBufferHeight - 90),
                        Color.White * returnToJunctionAlpha
                    );
                }


                _spriteBatch.End();



                // === 4. UI / Dialogue Box / Tutorial Text ===
                _spriteBatch.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.PointClamp);


                if (showframes > 0)
                {
                    showframes -= 0.5f;
                    byte alpha = (byte)MathHelper.Clamp(showframes, 0, 255);
                    _spriteBatch.DrawString(
                        Shibafont,
                        "wasd/arrowkeys to move, space to interact, shift to sprint",
                        new Vector2(0, _graphics.PreferredBackBufferHeight - 60),
                        Color.White * (alpha / 255f)
                    );
                }

                if (GamePlayer != null && GamePlayer.UnseenDialogue.Count > 0)
                {
                    string fullLine = GamePlayer.UnseenDialogue[0].Item2;
                    string visible = fullLine.Substring(0, Math.Min(GamePlayer.CurrentChar, fullLine.Length));
                    Rectangle dialogueBox = new Rectangle(30, _graphics.PreferredBackBufferHeight - 120, _graphics.PreferredBackBufferWidth - 60, 90);
                    _spriteBatch.Draw(_whitePixel, dialogueBox, Color.Black * 0.8f);

                    Color textColor = GamePlayer.UnseenDialogue[0].Item1;
                    _spriteBatch.DrawString(Shibafont, visible, new Vector2(50, _graphics.PreferredBackBufferHeight - 100), textColor);
                }


                // Convert PlayerHitbox (which is in world space) to screen space
                Vector2 playerTopLeft = new Vector2(PlayerHitbox.X, PlayerHitbox.Y);
                Vector2 stl = playerTopLeft - GamePlayer.Position.ToVector2() + screenCenter;

                // Draw translucent yellow box (or use whatever color)
                Rectangle playerBoxScreen = new Rectangle(
                    (int)stl.X,
                    (int)stl.Y,
                    PlayerHitbox.Width,
                    PlayerHitbox.Height
                );


                // === Draw trophies if won ===
                void DrawTrophy(Icosahedron trophy)
                {
                    foreach (var tri in trophy.VisibleTriangles)
                    {
                        Vector2 p0 = tri.P0;
                        Vector2 p1 = tri.P1;
                        Vector2 p2 = tri.P2;

                        VertexPositionColor[] verts = new VertexPositionColor[3]
                        {
            new VertexPositionColor(new Vector3(p0, 0), tri.Color),
            new VertexPositionColor(new Vector3(p1, 0), tri.Color),
            new VertexPositionColor(new Vector3(p2, 0), tri.Color),
                        };

                        GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, verts, 0, 1);
                    }
                }

                GraphicsDevice.DepthStencilState = DepthStencilState.None;
                GraphicsDevice.RasterizerState = RasterizerState.CullNone;

                foreach (var pass in basicEffect.CurrentTechnique.Passes)
                {
                    pass.Apply();

                    if (RedWon) DrawTrophy(redTrophy);
                    if (GreenWon) DrawTrophy(greenTrophy);
                    if (BlueWon) DrawTrophy(blueTrophy);
                }


                if (jFlashTimer > 0f)
                {
                    float alpha = MathHelper.Clamp(jFlashTimer / jFlashDuration, 0f, 1f);
                    _spriteBatch.Draw(
                        _whitePixel,
                        new Rectangle(0, 0, _graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight),
                        Color.Black * alpha
                    );
                }


                //_spriteBatch.Draw(_whitePixel, playerBoxScreen, Color.Yellow * 0.4f);

                _spriteBatch.End();

            }
            else
            {

            }
            // === 5. Title Screen Fade ===
            if (TitleTransparency > 0)
            {
                _spriteBatch.Begin(blendState: BlendState.AlphaBlend);
                _spriteBatch.Draw(Title, new Rectangle(0, 0, _graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight), Color.White * TitleTransparency);
                _spriteBatch.End();
            }


            if (isFadingToWhite)
            {
                _spriteBatch.Begin();
                _spriteBatch.Draw(_whitePixel, new Rectangle(0, 0, _graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight), Color.White * endingFadeAlpha);
                _spriteBatch.End();
            }


            base.Draw(gameTime);
        }

    }
}
