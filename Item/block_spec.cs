using System;
using System.Drawing;
using game_test.Physics_2D;
using System.Numerics;

namespace game_test.Item
{
    public enum Block_type { Steel = 0, Dirt = 1,Grass = 2, Platform = 3 }
    public readonly struct Block_spec
    {
        public Block_type Type { get; }
        public Material2 Material { get; }
        public Bitmap Picture { get; }        // 静态共享，不归任何 Block 实例所有

        private Block_spec(Block_type key, Material2 material, Color tint)
        {
            Type = key;
            Material = material;
            var bmp = new Bitmap(32,32);
            using (var g = Graphics.FromImage(bmp)) g.Clear(tint);
            Picture = bmp;
        }

        // 唯一注册点：下标就是 (int)Block_type
        private static readonly Block_spec[] Table =
        {
            new Block_spec(Block_type.Steel,    Material2.Ground,   Color.Gray),//0
            new Block_spec(Block_type.Dirt,     Material2.Default,  Color.SaddleBrown),//1
            new Block_spec(Block_type.Grass,    Material2.Default,  Color.Green),//2
            new Block_spec(Block_type.Platform, Material2.Ground,   Color.Black),//3
        };

        static Block_spec()
        {
            int n = Enum.GetValues(typeof(Block_type)).Length;
            if (Table.Length != n)
                throw new InvalidOperationException($"枚举有 {n} 项，只注册了 {Table.Length} 项");
            for (int i = 0; i < Table.Length; i++)
                if ((int)Table[i].Type != i)
                    throw new InvalidOperationException($"下标 {i} 与枚举值 {Table[i].Type} 不对应");
        }

        public static Block_spec Of(Block_type key)
        {
            int i = (int)key;
            if ((uint)i >= (uint)Table.Length)
                throw new ArgumentOutOfRangeException(nameof(key));
            return Table[i];
        }
        public static Block_spec Of(int Block_id)
        {
            if ((uint)Block_id >= (uint)Table.Length)
                throw new ArgumentOutOfRangeException(nameof(Block_id));
            return Table[Block_id];
        }
    }
}
