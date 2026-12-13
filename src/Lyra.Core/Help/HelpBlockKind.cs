namespace Lyra.Core.Help;

/// <summary>The kind of a part of a help topic.</summary>
public enum HelpBlockKind
{
    Paragraph,
    Heading,
    Bullet,

    /// <summary>A key combination and what it does. <see cref="HelpBlock.Keys"/> holds the keys.</summary>
    Keys,

    /// <summary>A web link. <see cref="HelpBlock.Target"/> holds the address.</summary>
    Link,

    /// <summary>A link to another topic. <see cref="HelpBlock.Target"/> holds the topic id.</summary>
    TopicLink,

    /// <summary>A line of song markup or a path, shown in the mono font.</summary>
    Code,
}
