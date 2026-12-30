using Rapidex.UnitTest.Data.TestContent;
using static Rapidex.Data.RelationN2N;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Rapidex.UnitTest.Data.TestBase
{
    public abstract class RelationsTestBase<T> : DbDependedTestsBase<T> where T : IDbProvider
    {
        public RelationsTestBase(EachTestClassIsolatedFixtureFactory<DbWithProviderFixture<T>> factory) : base(factory)
        {
        }

        [Fact]
        public virtual void One2N_01_Concrete()
        {
            //MasterA/DetailB İki master ve her bir master'a 3'er detail eklenir.
            //Cache temizlenir
            //MasterA ve MasterB için detaylar alınarak kontrol edilir.

            //this.Fixture.ClearCaches();
            var db = Database.Dbs.AddMainDbIfNotExists();

            db.Metadata.AddIfNotExist<ConcreteEntity03>();
            db.Metadata.AddIfNotExist<ConcreteEntity04>();

            var dbScope = Database.Dbs.Db();
            dbScope.Structure.ApplyEntityStructure<ConcreteEntity03>();
            dbScope.Structure.ApplyEntityStructure<ConcreteEntity04>();

            using var work = db.BeginWork();

            var createData = (int scopeId) =>
            {
                ConcreteEntity04 masterEntity = work.New<ConcreteEntity04>();
                masterEntity.Number = RandomHelper.Random(100000);
                masterEntity.Save();

                List<ConcreteEntity03> details = new List<ConcreteEntity03>();
                for (int i = 0; i < 3; i++)
                {
                    ConcreteEntity03 detailEntity = work.New<ConcreteEntity03>();
                    detailEntity.Name = "Detail " + scopeId.ToString("00") + " " + i.ToString("00");
                    //detailEntity.Save();

                    details.Add(detailEntity);
                }

                masterEntity.Details01.Add(details);

                return (masterEntity, details);
            };

            var (masterEntity01, details01) = createData(1);
            var (masterEntity02, details02) = createData(2);

            work.CommitChanges();

            //Clear caches


            var ent01Details = masterEntity01.Details01.GetContent();

            Assert.Equal(3, ent01Details.Length );
            Assert.Equal("Detail 01 00", ent01Details[0].Name);
            Assert.Equal("Detail 01 01", ent01Details[1].Name);
            Assert.Equal("Detail 01 02", ent01Details[2].Name);

            var ent02Details = masterEntity02.Details01.GetContent();
            Assert.Equal(3, ent02Details.Length);
            Assert.Equal("Detail 02 00", ent02Details[0].Name);
            Assert.Equal("Detail 02 01", ent02Details[1].Name);
            Assert.Equal("Detail 02 02", ent02Details[2].Name);
        }

        //[Fact]
        //public virtual void One2N_02_ABC_Json()
        //{
        //    //MasterA/DetailB İki master ve her bir master'a 3'er detail eklenir.
        //    //Cache temizlenir
        //    //MasterA ve MasterB için detaylar alınarak kontrol edilir.
        //}

        //[Fact]
        //public virtual void One2N_02_ABC_Mixed()
        //{
        //    //MasterA (Json) /DetailB (Concrete) İki master ve her bir master'a 3'er detail eklenir.
        //    //Cache temizlenir
        //    //MasterA ve MasterB için detaylar alınarak kontrol edilir.
        //}

        ////[Fact]
        //public virtual void One2N_02_ABC_CyclicDependency()
        //{
        //    //EntityA.Prop = EntityB, EntityB.Prop = EntityA
        //    //Bunun master / detail olani
        //}



        //[Fact]
        //public virtual void Reference_0X_ABC_CyclicDependency()
        //{
        //    //EntityA.Prop = EntityB, EntityB.Prop = EntityA
        //}


        [Fact]
        public virtual void N2N_01_Concrete()
        {
            var db = Database.Dbs.AddMainDbIfNotExists();

            db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest02>();
            db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest01>();

            db.Structure.DropEntity("ConcreteEntityForN2NTest01Junction");
            db.Structure.DropEntity<ConcreteEntityForN2NTest02>();
            db.Structure.DropEntity<ConcreteEntityForN2NTest01>();

            db.Structure.ApplyEntityStructure<ConcreteEntityForN2NTest02>();
            db.Structure.ApplyEntityStructure<ConcreteEntityForN2NTest01>();


            using var work = db.BeginWork();

            var relatedEntity01 = work.New<ConcreteEntityForN2NTest02>();
            relatedEntity01.Name = "Related Entity 01";
            relatedEntity01.Save();

            var relatedEntity02 = work.New<ConcreteEntityForN2NTest02>();
            relatedEntity02.Name = "Related Entity 02";
            relatedEntity02.Save();


            var entity01 = work.New<ConcreteEntityForN2NTest01>();
            entity01.Name = "Entity 01";
            entity01.Save();

            entity01.Relation01.Add(relatedEntity01);
            entity01.Relation01.Add(relatedEntity02);
            entity01.Save();

            var entity02 = work.New<ConcreteEntityForN2NTest01>();
            entity02.Name = "Entity 02";
            entity02.Save();

            work.CommitChanges();

            long entity1Id = entity01.Id;
            long entity2Id = entity02.Id;

            //Clear cache

            var entity1 = db.Find<ConcreteEntityForN2NTest01>(entity1Id).Result;
            var relations01 = entity1.Relation01.GetContent();
            Assert.Equal(2, relations01.Length);

            var entity2 = db.Find<ConcreteEntityForN2NTest01>(entity2Id).Result;
            var relations02 = entity2.Relation01.GetContent();
            Assert.Empty(relations02);




        }

        [Fact]
        public virtual void N2N_02_Json()
        {

            var db = Database.Dbs.AddMainDbIfNotExists();

            string content = this.Fixture.GetFileContentAsString("TestContent\\json\\jsonEntity10.forN2N.json");
            var em1 = db.Metadata.AddJson(content);
            content = this.Fixture.GetFileContentAsString("TestContent\\json\\jsonEntity11.forN2N.json");
            var em2 = db.Metadata.AddJson(content);

            db.Structure.DropEntity("myJsonEntity11Junction");
            db.Structure.DropEntity("myJsonEntity10");
            db.Structure.DropEntity("myJsonEntity11");

            db.Structure.ApplyEntityStructure(em1.First());
            db.Structure.ApplyEntityStructure(em2.First());

            using var work = db.BeginWork();

            var relatedEntity01 = work.New("myJsonEntity10");
            relatedEntity01["Name"] = "Related Entity 01";
            relatedEntity01.Save();

            var relatedEntity02 = work.New("myJsonEntity10");
            relatedEntity02["Name"] = "Related Entity 02";
            relatedEntity02.Save();


            var entity01 = work.New("myJsonEntity11");
            entity01["Name"] = "Entity 01";
            entity01.Save();

            ((RelationN2N)entity01["Relation01"]).Add(relatedEntity01);
            ((RelationN2N)entity01["Relation01"]).Add(relatedEntity02);
            entity01.Save();

            var entity02 = work.New("myJsonEntity11");
            entity02["Name"] = "Entity 02";
            entity02.Save();

            work.CommitChanges();

            long entity1Id = entity01.GetId().As<long>();
            long entity2Id = entity02.GetId().As<long>();

            //Clear cache

            var entity1 = db.Find("myJsonEntity11", entity1Id);
            var relations01 = ((RelationN2N)entity01["Relation01"]).GetContent();
            Assert.Equal(2, relations01.Length);

            var entity2 = db.Find("myJsonEntity11", entity2Id);
            var relations02 = ((RelationN2N)entity02["Relation01"]).GetContent();
            Assert.Empty(relations02);



        }

        [Fact]
        public virtual void N2N_03_JunctionNaming()
        {
            var db = Database.Dbs.AddMainDbIfNotExists();
            db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest02>();
            db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest01>();

            var sourceEm = db.Metadata.Get<ConcreteEntityForN2NTest01>();
            var relationFm = sourceEm.Fields.Get(nameof(ConcreteEntityForN2NTest01.Relation01)) as VirtualRelationN2NDbFieldMetadata;
            relationFm.NotNull();

            Assert.Equal("ConcreteEntityForN2NTest01Junction", relationFm.JunctionEntityName);
            Assert.Equal("Relation01_ConcreteEntityForN2NTest01", relationFm.JunctionSourceFieldName);
            Assert.Equal("Relation01_ConcreteEntityForN2NTest02", relationFm.JunctionTargetFieldName);

            var junctionEm = db.Metadata.Get(relationFm.JunctionEntityName);
            junctionEm.NotNull();
            Assert.False(junctionEm.IsPremature);
            Assert.Equal(sourceEm.Prefix, junctionEm.Prefix);
            Assert.True(junctionEm.Fields.ContainsKey(relationFm.JunctionSourceFieldName));
            Assert.True(junctionEm.Fields.ContainsKey(relationFm.JunctionTargetFieldName));
            Assert.True(junctionEm.Fields.ContainsKey("Relation02_ConcreteEntityForN2NTest01"));
            Assert.True(junctionEm.Fields.ContainsKey("Relation02_ConcreteEntityForN2NTest02"));
        }

        [Fact]
        public virtual void N2N_04_MultiplePropertiesSameTarget()
        {
            var db = Database.Dbs.AddMainDbIfNotExists();
            db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest02>();
            db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest01>();

            db.Structure.DropEntity("ConcreteEntityForN2NTest01Junction");
            db.Structure.DropEntity<ConcreteEntityForN2NTest02>();
            db.Structure.DropEntity<ConcreteEntityForN2NTest01>();
            db.Structure.ApplyEntityStructure<ConcreteEntityForN2NTest02>();
            db.Structure.ApplyEntityStructure<ConcreteEntityForN2NTest01>();

            using var work = db.BeginWork();

            var related01 = work.New<ConcreteEntityForN2NTest02>();
            related01.Name = "Related 01";
            related01.Save();

            var related02 = work.New<ConcreteEntityForN2NTest02>();
            related02.Name = "Related 02";
            related02.Save();

            var entity01 = work.New<ConcreteEntityForN2NTest01>();
            entity01.Name = "Entity 01";
            entity01.Save();
            entity01.Relation01.Add(related01);
            entity01.Relation02.Add(related02);
            entity01.Save();
            work.CommitChanges();

            var loaded = db.Find<ConcreteEntityForN2NTest01>(entity01.Id).Result;
            var relation01 = loaded.Relation01.GetContent();
            var relation02 = loaded.Relation02.GetContent();

            Assert.Single(relation01);
            Assert.Equal(related01.Id, relation01[0].Id);
            Assert.Single(relation02);
            Assert.Equal(related02.Id, relation02[0].Id);
        }

        [Fact]
        public virtual void N2N_05_RemoveRelation()
        {
            var db = Database.Dbs.AddMainDbIfNotExists();
            db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest02>();
            db.Metadata.AddIfNotExist<ConcreteEntityForN2NTest01>();

            db.Structure.DropEntity("ConcreteEntityForN2NTest01Junction");
            db.Structure.DropEntity<ConcreteEntityForN2NTest02>();
            db.Structure.DropEntity<ConcreteEntityForN2NTest01>();
            db.Structure.ApplyEntityStructure<ConcreteEntityForN2NTest02>();
            db.Structure.ApplyEntityStructure<ConcreteEntityForN2NTest01>();

            using var work = db.BeginWork();

            var related01 = work.New<ConcreteEntityForN2NTest02>();
            related01.Name = "Related 01";
            related01.Save();

            var related02 = work.New<ConcreteEntityForN2NTest02>();
            related02.Name = "Related 02";
            related02.Save();

            var entity01 = work.New<ConcreteEntityForN2NTest01>();
            entity01.Name = "Entity 01";
            entity01.Save();
            entity01.Relation01.Add(related01);
            entity01.Relation01.Add(related02);
            entity01.Save();
            work.CommitChanges();

            using var work2 = db.BeginWork();
            var loaded = db.Find<ConcreteEntityForN2NTest01>(entity01.Id).Result;
            loaded.Relation01.Remove(related01);
            loaded.Save();
            work2.CommitChanges();

            var reloaded = db.Find<ConcreteEntityForN2NTest01>(entity01.Id).Result;
            var remaining = reloaded.Relation01.GetContent();
            Assert.Single(remaining);
            Assert.Equal(related02.Id, remaining[0].Id);
        }

        [Fact]
        public virtual void N2N_06_JsonJunctionNaming()
        {
            var db = Database.Dbs.AddMainDbIfNotExists();
            string content = this.Fixture.GetFileContentAsString("TestContent\\json\\jsonEntity10.forN2N.json");
            db.Metadata.AddJson(content);
            content = this.Fixture.GetFileContentAsString("TestContent\\json\\jsonEntity11.forN2N.json");
            db.Metadata.AddJson(content);

            var sourceEm = db.Metadata.Get("myJsonEntity11");
            var relationFm = sourceEm.Fields.Get("Relation01") as VirtualRelationN2NDbFieldMetadata;
            relationFm.NotNull();

            Assert.Equal("myJsonEntity11Junction", relationFm.JunctionEntityName);
            Assert.Equal("Relation01_myJsonEntity11", relationFm.JunctionSourceFieldName);
            Assert.Equal("Relation01_myJsonEntity10", relationFm.JunctionTargetFieldName);

            var junctionEm = db.Metadata.Get(relationFm.JunctionEntityName);
            junctionEm.NotNull();
            Assert.False(junctionEm.IsPremature);
            Assert.Equal("utest", junctionEm.Prefix);
            Assert.True(junctionEm.Fields.ContainsKey(relationFm.JunctionSourceFieldName));
            Assert.True(junctionEm.Fields.ContainsKey(relationFm.JunctionTargetFieldName));
        }

        [Fact]
        public virtual void N2N_07_SelfRelation()
        {
            var db = Database.Dbs.AddMainDbIfNotExists();
            db.Metadata.AddIfNotExist<ConcreteEntityForN2NSelfTest>();

            var sourceEm = db.Metadata.Get<ConcreteEntityForN2NSelfTest>();
            var relationFm = sourceEm.Fields.Get(nameof(ConcreteEntityForN2NSelfTest.Friends)) as VirtualRelationN2NDbFieldMetadata;
            relationFm.NotNull();
            Assert.Equal("Friends_ConcreteEntityForN2NSelfTest", relationFm.JunctionSourceFieldName);
            Assert.Equal("Friends_ConcreteEntityForN2NSelfTestTarget", relationFm.JunctionTargetFieldName);

            db.Structure.DropEntity("ConcreteEntityForN2NSelfTestJunction");
            db.Structure.DropEntity<ConcreteEntityForN2NSelfTest>();
            db.Structure.ApplyEntityStructure<ConcreteEntityForN2NSelfTest>();

            using var work = db.BeginWork();
            var person01 = work.New<ConcreteEntityForN2NSelfTest>();
            person01.Name = "Person 01";
            person01.Save();

            var person02 = work.New<ConcreteEntityForN2NSelfTest>();
            person02.Name = "Person 02";
            person02.Save();

            person01.Friends.Add(person02);
            person01.Save();
            work.CommitChanges();

            var loaded = db.Find<ConcreteEntityForN2NSelfTest>(person01.Id).Result;
            var friends = loaded.Friends.GetContent();
            Assert.Single(friends);
            Assert.Equal(person02.Id, friends[0].Id);

            var other = db.Find<ConcreteEntityForN2NSelfTest>(person02.Id).Result;
            Assert.Empty(other.Friends.GetContent());
        }
    }
}
