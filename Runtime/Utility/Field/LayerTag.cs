using System;
using Sirenix.OdinInspector;
using UnityEngine;

[Serializable, InlineProperty]
public struct LayerTag
{
    [HorizontalGroup, LabelWidth(35)] public LayerMask layer;
    [HorizontalGroup, LabelWidth(25), TagField] public string tag;

    public LayerTag(LayerMask layer, string tag)
    {
        this.layer = layer;
        this.tag = tag;
    }
}
