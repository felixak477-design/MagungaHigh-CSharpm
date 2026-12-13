using System;
using Zenova.Core.Models;
using Zenova.Core.Services;

var auth = new AuthAndProfileService();
var feed = new FeedAndThoughtService();
var social = new MessagingAndSocialService();

// 1. Register user & test resendable verification + same-email/new-phone login
var reg = auth.RegisterOrSignInWithNewPhone(
    fullName: "Amina Otieno",
    email: "amina@example.com",
    phoneNumber: "+254700000001",
    dateOfBirth: new DateTime(2004, 5, 14),
    passwordHash: "hashed_pass_1");

Console.WriteLine($"Register: {reg.Message}");
var verified = auth.VerifyEmail(reg.Token!);
Console.WriteLine($"Verify: {verified.Message}");

var sameEmailNewPhone = auth.RegisterOrSignInWithNewPhone(
    fullName: "Amina Otieno",
    email: "amina@example.com",
    phoneNumber: "+254700000099",
    dateOfBirth: new DateTime(2004, 5, 14),
    passwordHash: "hashed_pass_1");
Console.WriteLine($"New Phone on Same Email: {sameEmailNewPhone.Message}");

// 2. Test DOB change blocked without ID proof, then allowed with ID proof
var blockedDob = auth.UpdateProfile(
    userId: reg.User!.UserId,
    newDateOfBirth: new DateTime(2003, 5, 14),
    idDocumentProofUrl: null);
Console.WriteLine($"DOB without ID: {blockedDob.Message}");

var allowedDob = auth.UpdateProfile(
    userId: reg.User.UserId,
    newDateOfBirth: new DateTime(2003, 5, 14),
    idDocumentProofUrl: "https://storage.zenova.app/ids/amina-id.jpg");
Console.WriteLine($"DOB with ID: {allowedDob.Message}");

// 3. Publish a 25-hour thought & a post with a filter + song + viewer count
var thought = feed.PublishDailyThought(reg.User.UserId, "Study group tonight at 7 PM!");
Console.WriteLine($"Thought active at +24h? {!thought.IsExpired(thought.CreatedAtUtc.AddHours(24))}");
Console.WriteLine($"Thought expired at +26h? {thought.IsExpired(thought.CreatedAtUtc.AddHours(26))}");

var songs = feed.GetAvailableSongs();
var post = feed.CreatePost(
    authorId: reg.User.UserId,
    caption: "Evening walk & beats",
    mediaUrl: "https://cdn.zenova.app/videos/walk.mp4",
    isVideo: true,
    filter: MediaFilterType.WarmSunset,
    songId: songs[0].SongId,
    visibility: AudienceVisibility.Public);

// Simulate 1,050 followers and 250 verified views -> 2 blocks * 5 KES = 10.00 KES
for (int i = 0; i < 1050; i++)
{
    reg.User.FollowerIds.Add($"follower_{i}");
}
reg.User.VerifiedViewsCount = 250;

var money = social.GetMonetizationReport(reg.User);
Console.WriteLine($"Monetization Eligible: {money.IsEligible}, Earned: {money.TotalEarnedKes} KES, Next Block In: {money.ViewsUntilNextBlock} views");
