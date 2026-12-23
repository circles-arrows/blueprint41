#nullable disable
#pragma warning disable S101 // Types should be named in PascalCase
#pragma warning disable CS8981 // Names should not be lower type only
#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable VSSpell001 // Spell Check

using System;
using System.Collections.Generic;

using Blueprint41;
using Blueprint41.Query;
using Blueprint41.Events;

namespace Datastore.Query
{
public partial class PERSON_HAS_DOCUMENT_REL : RELATIONSHIP, IFromIn_PERSON_HAS_DOCUMENT_REL, IFromOut_PERSON_HAS_DOCUMENT_REL    {
        public override string NEO4J_TYPE
        {
            get
            {
                return "HAS_DOCUMENT";
            }
        }
        public override AliasResult RelationshipAlias { get; protected set; }
        
        internal PERSON_HAS_DOCUMENT_REL(Blueprint41.Query.Node parent, DirectionEnum direction) : base(parent, direction) { }

        public PERSON_HAS_DOCUMENT_REL Alias(out PERSON_HAS_DOCUMENT_ALIAS alias)
        {
            alias = new PERSON_HAS_DOCUMENT_ALIAS(this);
            RelationshipAlias = alias;
            return this;
        } 
        public PERSON_HAS_DOCUMENT_REL Repeat(int maxHops)
        {
            return Repeat(1, maxHops);
        }
        public new PERSON_HAS_DOCUMENT_REL Repeat(int minHops, int maxHops)
        {
            base.Repeat(minHops, maxHops);
            return this;
        }

        IFromIn_PERSON_HAS_DOCUMENT_REL IFromIn_PERSON_HAS_DOCUMENT_REL.Alias(out PERSON_HAS_DOCUMENT_ALIAS alias)
        {
            return Alias(out alias);
        }
        IFromOut_PERSON_HAS_DOCUMENT_REL IFromOut_PERSON_HAS_DOCUMENT_REL.Alias(out PERSON_HAS_DOCUMENT_ALIAS alias)
        {
            return Alias(out alias);
        }
        IFromIn_PERSON_HAS_DOCUMENT_REL IFromIn_PERSON_HAS_DOCUMENT_REL.Repeat(int maxHops)
        {
            return Repeat(maxHops);
        }
        IFromIn_PERSON_HAS_DOCUMENT_REL IFromIn_PERSON_HAS_DOCUMENT_REL.Repeat(int minHops, int maxHops)
        {
            return Repeat(minHops, maxHops);
        }
        IFromOut_PERSON_HAS_DOCUMENT_REL IFromOut_PERSON_HAS_DOCUMENT_REL.Repeat(int maxHops)
        {
            return Repeat(maxHops);
        }
        IFromOut_PERSON_HAS_DOCUMENT_REL IFromOut_PERSON_HAS_DOCUMENT_REL.Repeat(int minHops, int maxHops)
        {
            return Repeat(minHops, maxHops);
        }


        public PERSON_HAS_DOCUMENT_IN In { get { return new PERSON_HAS_DOCUMENT_IN(this); } }
        public class PERSON_HAS_DOCUMENT_IN
        {
            private PERSON_HAS_DOCUMENT_REL Parent;
            internal PERSON_HAS_DOCUMENT_IN(PERSON_HAS_DOCUMENT_REL parent)
            {
                Parent = parent;
            }

            public PersonNode Person { get { return new PersonNode(Parent, DirectionEnum.In); } }
        }

        public PERSON_HAS_DOCUMENT_OUT Out { get { return new PERSON_HAS_DOCUMENT_OUT(this); } }
        public class PERSON_HAS_DOCUMENT_OUT
        {
            private PERSON_HAS_DOCUMENT_REL Parent;
            internal PERSON_HAS_DOCUMENT_OUT(PERSON_HAS_DOCUMENT_REL parent)
            {
                Parent = parent;
            }

            public DocumentNode Document { get { return new DocumentNode(Parent, DirectionEnum.Out); } }
            public PictureNode Picture { get { return new PictureNode(Parent, DirectionEnum.Out); } }
            public InvoiceNode Invoice { get { return new InvoiceNode(Parent, DirectionEnum.Out); } }
        }
    }

    public interface IFromIn_PERSON_HAS_DOCUMENT_REL
    {
        IFromIn_PERSON_HAS_DOCUMENT_REL Alias(out PERSON_HAS_DOCUMENT_ALIAS alias);
        IFromIn_PERSON_HAS_DOCUMENT_REL Repeat(int maxHops);
        IFromIn_PERSON_HAS_DOCUMENT_REL Repeat(int minHops, int maxHops);

        PERSON_HAS_DOCUMENT_REL.PERSON_HAS_DOCUMENT_OUT Out { get; }
    }
    public interface IFromOut_PERSON_HAS_DOCUMENT_REL
    {
        IFromOut_PERSON_HAS_DOCUMENT_REL Alias(out PERSON_HAS_DOCUMENT_ALIAS alias);
        IFromOut_PERSON_HAS_DOCUMENT_REL Repeat(int maxHops);
        IFromOut_PERSON_HAS_DOCUMENT_REL Repeat(int minHops, int maxHops);

        PERSON_HAS_DOCUMENT_REL.PERSON_HAS_DOCUMENT_IN In { get; }
    }

    public class PERSON_HAS_DOCUMENT_ALIAS : AliasResult
    {
        private PERSON_HAS_DOCUMENT_REL Parent;

        internal PERSON_HAS_DOCUMENT_ALIAS(PERSON_HAS_DOCUMENT_REL parent)
        {
            Parent = parent;

            CreationDate = new DateTimeResult(this, "CreationDate", Blueprint41.UnitTest.DataStore.MockModel.Model.Relations["PERSON_HAS_DOCUMENT"], Blueprint41.UnitTest.DataStore.MockModel.Model.Relations["PERSON_HAS_DOCUMENT"].Properties["CreationDate"]);
        }

        public Assignment[] Assign(JsNotation<System.DateTime?> CreationDate = default)
        {
            List<Assignment> assignments = new List<Assignment>();
            if (CreationDate.HasValue) assignments.Add(new Assignment(this.CreationDate, CreationDate));

            return assignments.ToArray();
        }

        public DateTimeResult CreationDate { get; private set; } 
    }
}
