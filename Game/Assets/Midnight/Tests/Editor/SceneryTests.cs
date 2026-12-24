using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public class SceneryTests
    {
        [Test]
        public void EverySprayHasLeavesGapsAndAnEmptyBorder()
        {
            const int size=LeafSheet.Cell;
            var shares=new HashSet<int>();
            for(int kind=0;kind<LeafSheet.Columns*LeafSheet.Rows;kind++)
            {
                var cell=LeafSheet.Draw(kind);
                float share=LeafSheet.Coverage(cell,1);
                Assert.That(share,Is.InRange(.16f,.60f),"Spray "+kind);
                shares.Add(Mathf.RoundToInt(share*2000));
                // Sprays lie side by side on one sheet. Nothing may touch the edge.
                for(int i=0;i<size;i++)
                    foreach(int at in new[]{i,(size-1)*size+i,i*size,i*size+size-1}) Assert.AreEqual(0,cell[at].r,"Edge of spray "+kind);
            }
            Assert.GreaterOrEqual(shares.Count,7,"The sprays should differ");
        }

        [Test]
        public void TowerSeedsGiveManyFinishes()
        {
            // The shader chooses walls, lamps and activity from this one number.
            var keys=new HashSet<float>();
            for(int seed=0;seed<400;seed++)
            {
                int rgb=QuayStreets.Skin(0x33475A,seed);
                Assert.AreEqual(0x33475A&0xF8F8F8,rgb&0xF8F8F8);
                keys.Add((rgb>>16)*1.3f+(rgb>>8&255)*2.7f+(rgb&255)*.9f);
            }
            Assert.Greater(keys.Count,150);
        }
    }
}
