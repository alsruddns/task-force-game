using System.Linq;
using NUnit.Framework;

namespace TaskForce.Rts.Tests
{
    public sealed class Qa21SourceRoleLabelsTests
    {
        [Test]
        public void ExpandedRoleCatalogCarriesApprovedSkillAndTrainingLabels()
        {
            var roles = DevelopmentRoleCatalog.Roles.Where(role => role.Qa21SourceOnly).ToArray();
            var expectedQwer = new[]
            {
                "간접화력 전문훈련/집중화력/화력 재정비/광역화력 지원",
                "유탄 전문훈련/연막탄/전술 가속/제압지대",
                "전자전 전문훈련/신호 탐지/EMP/인지 교란",
                "드론 전문훈련/무인항공기 지원 요청/물자 탐색/무인항공기 전문화",
                "전차 전문훈련/전차 소환/긴급 정비/전차 전문화"
            };
            var slots = new[] { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R };
            Assert.That(roles.Select(role => string.Join("/", slots.Select(slot => role.Skill(slot).Value.Korean))),
                Is.EqualTo(expectedQwer));
            Assert.That(roles.All(role => role.Training.Count == 4 && role.Training[0].Korean == "자가 응급치료"),
                Is.True);
            var tank = roles.Single(role => role.Id == "tank-crew");
            Assert.That(tank.Training.Select(rank => rank.Korean),
                Is.EqualTo(new[] { "자가 응급치료", "자가 정비", "정비 숙련", "기갑 지원 숙련" }));
        }
    }
}
