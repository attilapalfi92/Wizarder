internal sealed partial class ReviewObjects
{
    static partial void LakeAnnex(Annex a)
    {
        a.Group("Glassmere belfry",6,120,Glassmere.Island,-69,.427f,
            "Bell isle steps","Bell isle piers","Bell isle tracery","The bronze knell","Bell isle spire");
        var gap=UnityEngine.Vector2.Lerp(Glassmere.Pier,Glassmere.PierEnd,.6875f);
        a.Group("Forsaken jetty",14,120,gap,22,.391f,7,"Forsaken jetty","Shattered mooring");
        a.Group("Isle landing",22,120,Glassmere.Island,-61.29f,.354f,"Isle landing","Isle lamp",Glassmere.Flight);
        a.Sample("Pressure ridge",30,120,"Pressure ridge",.754f);
        a.Sample("Broken floe",38,120,"Broken floe",1.19f);
    }
}
