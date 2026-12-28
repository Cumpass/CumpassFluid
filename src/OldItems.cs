using System.Linq;
using HarmonyLib;
using Sideloader.AutoResolver;
using Studio;

namespace CumpassFluid
{
    // The four shapes were part of the mod cumpass.studioitems once. Sideloader cannot move studio items to another mod, so scenes from then are led to the new one here.
    // The scene file is not changed. Saved again, it names the new mod.
    internal static class OldItems
    {
        private const string Old = "cumpass.studioitems", New = "cumpass.fluid.items";
        private const int First = 15, Last = 18, Category = 775503;   // the numbers of the shapes are the same in both

        internal static void Add(string id)
        {
            var from = AccessTools.Method(typeof(UniversalAutoResolver), "ResolveStudioObject", new[] { typeof(StudioResolveInfo), typeof(ObjectInfo), AccessTools.Inner(typeof(UniversalAutoResolver), "ResolveType") });
            new Harmony(id).Patch(from, prefix: new HarmonyMethod(typeof(OldItems), "Lead"));
        }

        private static void Lead(StudioResolveInfo __0, ObjectInfo __1, object __2)
        {
            var item = __1 as OIItemInfo;
            if (item == null || __2.ToString() != "Load" || __0.GUID != Old || item.no < First || item.no > Last) return;
            if (!UniversalAutoResolver.GetStudioResolveInfos(New, item.no, true).Any()) return;   // the new mod is not there
            __0.GUID = New;
            AccessTools.Property(typeof(OIItemInfo), "category").SetValue(item, Category, null);
        }
    }
}
