namespace LockIn.Tests;

using LockIn.Helpers;

public class HashHelperTests
{
    [Fact]
    public void ToBase64_UnlockPassword_MatchesSpecReference()
    {
        Assert.Equal("dW5sb2NrbXlsb2NraW4=", HashHelper.ToBase64("unlockmylockin"));
    }

    [Fact]
    public void ToBase64_EmptyString_ReturnsEmpty_DoesNotThrow()
    {
        Assert.Equal(string.Empty, HashHelper.ToBase64(string.Empty));
    }

    [Fact]
    public void ToMd5Hex_EmptyString_MatchesRfc1321Vector_DoesNotThrow()
    {
        Assert.Equal("d41d8cd98f00b204e9800998ecf8427e", HashHelper.ToMd5Hex(string.Empty));
    }

    [Fact]
    public void ToMd5Hex_Abc_MatchesRfc1321Vector()
    {
        Assert.Equal("900150983cd24fb0d6963f7d28e17f72", HashHelper.ToMd5Hex("abc"));
    }

    [Fact]
    public void ToMd5Hex_MessageDigest_MatchesRfc1321Vector()
    {
        Assert.Equal("f96b697d7cb7938d525a2f31aaf161d0", HashHelper.ToMd5Hex("message digest"));
    }

    [Fact]
    public void ToMd5Hex_ReturnsLowercase32CharHex()
    {
        var hash = HashHelper.ToMd5Hex("unlockmylockin");
        Assert.Equal(hash.ToLowerInvariant(), hash);
        Assert.Matches("^[0-9a-f]{32}$", hash);
    }
}
