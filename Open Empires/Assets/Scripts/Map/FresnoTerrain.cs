using UnityEngine;
using static UnityEngine.Mathf;

namespace OpenEmpires
{
// Local coordinates are identical to the reference camera in ValleyM03.
// MapData owns both the collision sample heights and the navigation grid.
public static class FresnoTerrain
{
    public const int Size=144, Origin=Size/2;
    public static float Strand(float z,float side) =>
        .5f+.35f*Sin(.79f*z+side*2.7f)+.15f*Sin(1.71f*z-side);
    public static float Noise(float x,float z) => PerlinNoise(x+57,z+37);
    public static float S(float a,float b,float v) => SmoothStep(0,1,InverseLerp(a,b,v));
    public static float Channel(float z) => 8.4f+1.64f*Sin(.35f*z)+.92f*Sin(.63f*z+.3f);
    public static float Width(float z) => 1.94f+1.72f*Exp(-Pow((z+4)/3,2))+.28f*Cos(z);
    public static float Bank(float x,float z) => Abs(x-Channel(z))-Width(z);
    public static float Shelf(float x,float z) => S(8,10,z+Min(1.7f,Abs(x-Channel(z))*.29f)+.52f*Sin(x*2));
    public static float Road(float x,float z) => Min(Abs(z+2+.7f*Sin(.52f*x)),Abs(x+3+1.5f*Sin(.45f*z)));
    public static float Forest(float x,float z) => S(7,12,Max(Abs(x+2),Abs(z))+3*Noise(x*.24f,z*.24f)-1);
    public static float Relief(float x,float z)
    {
        float hill=3.6f*Exp(-Pow((x+12)/5,2)-Pow((z-4)/5,2));
        float peak=5*Exp(-Pow((x+1)/6,2)-Pow((z-13)/4,2));
        float upland=hill+peak+Forest(x,z)*(Noise(x*.28f,z*.28f)-.35f);
        return 3.25f*Shelf(x,z)+Lerp(-1.45f,upland,S(-1.1f,1.2f,Bank(x,z)));
    }
    public static float Littoral(float x,float z)
    {
        float bank=Bank(x,z), shore=Strand(z,Sign(x-Channel(z)));
        float baseHeight=Relief(x,z);
        float shallows=-.62f+.32f*bank+.12f*(Noise(x*2,z*2)-.5f);
        return Lerp(baseHeight,shallows,S(-1.65f,-.5f,bank)*S(1.05f,.3f,bank)*shore*S(7,4,z));
    }

    public static void Fill(MapData map)
    {
        map.IsFresno=true;
        map.BasePositions=new[]{new Vector2Int(Origin-7,Origin-1),new Vector2Int(Origin-7,Origin-45)};
        for(int i=0;i<Size;i++)
        for(int j=0;j<Size;j++)
        {
            float x=i-Origin+.5f,z=j-Origin+.5f;
            map.Heights[i,j]=Littoral(x,z)/8;
            // Expand by a tile corner and the animated shore displacement.
            bool channel=Bank(x,z)<1.02f || Bank(x,z-.5f)<.72f || Bank(x,z+.5f)<.72f;
            bool shelf=Shelf(x,z+2.55f)>.05f;
            bool steep=Abs(Relief(x,z+.5f)-Relief(x,z-.5f))>.57f ||
                Abs(Relief(x+.5f,z)-Relief(x-.5f,z))>.57f;
            // East bank and the high plateau are scenery, not disconnected buildable islands.
            bool backdrop=x>Channel(z) || x < -29 || z < -53 || (x < -9 && z>-.5f);
            map.Tiles[i,j]=channel?TileType.River:shelf||steep||backdrop?TileType.Cliff:TileType.Grass;
        }
    }
}
}
