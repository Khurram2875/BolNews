-- BOL News production only: loads the About / Contact / Advertise / Blogs / Branded Content / Editorial Policy /
-- Privacy / Terms pages that used to be hard-coded in Views/Home/Information.cshtml into Publisher Settings,
-- with the same wording and the same browser/search titles, and the VIDEOS / URDU main-menu links.
-- Run AFTER Combined_Upgrade.sql. Safe to re-run: a page is filled only while its field is still empty, so edits
-- made later in Publisher Settings are never overwritten. Do NOT run this on other customers' databases.
SET NAMES utf8mb4;

-- about
UPDATE `SiteProfiles` SET `AboutContent` = '<!--seo-title: About Bol News - Trusted Pakistan and World News media-->
<h1>About Us - Bol News</h1>
<p>Bol News is Pakistan’s leading digital news platform, delivering accurate, timely, and engaging news across politics, business, technology, sports, culture, and entertainment. Our mission is to inform, empower, and connect audiences through trustworthy journalism, innovative storytelling, and digital-first solutions.</p>
<p><strong>Our Vision:</strong> To be the most reliable, respected, and accessible digital news platform in Pakistan.</p>
<p><strong>Our Mission:</strong> To deliver fact-checked, impartial, and high-quality news and insights that help our audiences make informed decisions.</p>
<p><strong>Our Values:</strong> Accuracy: Verifying all facts before publishing. · Independence: Editorial decisions free from commercial or political influence. · Transparency: Clear labeling of opinion, news, and sponsored content. · Respect: Ethical reporting and responsible coverage of individuals and communities.</p>
<h2>To get in touch with our team:</h2>
<h3>Ms. Sophia Chishty</h3>
<p><strong>Chief Executive Officer, BOL Network</strong></p>
<h3>Rizwan Awan</h3>
<p><strong>Executive Director News, BOL TV</strong></p>'
WHERE `Id` = 1 AND (`AboutContent` IS NULL OR `AboutContent` = '');

-- contact
UPDATE `SiteProfiles` SET `ContactContent` = '<!--seo-title: Contact BOL News- Pakistan''s Trusted News Channel-->
<h1>Contact Us</h1>
<p>We welcome feedback, inquiries, and partnership proposals. Please contact the relevant team using the details below:</p>
<p>• General Inquiries: <a href="mailto:info@bolnews.com">info@bolnews.com</a> | <a href="tel:+922137170265">+92-(21)-37170265</a><br />• Editorial Feedback / Corrections: <a href="mailto:editorial@bolnews.com">editorial@bolnews.com</a><br />• Advertising / Commercial Enquiries: <a href="mailto:ads@bolnews.com">ads@bolnews.com</a></p>
<p><strong>Head Office:</strong> Bol-News Headquarters, Bolistan, BOL Road, Creek Cantonment, Karachi 75190, Sindh, Pakistan</p>
<p><strong>Social Media:</strong> Follow us @BOLNETWORK on Facebook, Twitter, and Instagram for updates and notifications.</p>'
WHERE `Id` = 1 AND (`ContactContent` IS NULL OR `ContactContent` = '');

-- advertise
UPDATE `SiteProfiles` SET `AdvertiseContent` = '<!--seo-title: Advertise With BOL News - Reach a Trusted News Audience-->
<h1>Advertise With Us</h1>
<p>Thank you for considering BOL News for your advertising needs. We offer a unique platform to showcase your brand and connect with our diverse and engaged audience.</p>
<h2>Why Advertise with BOL News?</h2>
<ul><li><strong>Extensive Reach:</strong> BOL News connects your brand with a large and diverse audience.</li><li><strong>Targeted Demographics:</strong> Reach audiences based on the content categories that matter to your campaign.</li><li><strong>Trusted News Source:</strong> Associate your brand with a credible platform.</li><li><strong>Customized Advertising Solutions:</strong> Flexible options, from display ads to sponsored content.</li><li><strong>Analytics and Reporting:</strong> Measure impressions, clicks, and campaign performance.</li></ul>
<h2>How to Advertise?</h2>
<p><strong>Explore Advertising Options:</strong> Choose the option that aligns with your marketing objectives.</p>
<p><strong>Contact Our Team:</strong> Please send blogs to <a href="mailto:blogs@bolnews.com">blogs@bolnews.com</a> with a one-line bio and contact number.</p>'
WHERE `Id` = 1 AND (`AdvertiseContent` IS NULL OR `AdvertiseContent` = '');

-- blogs
UPDATE `SiteProfiles` SET `BlogsContent` = '<!--seo-title: BOL News Blogs | Insights, Opinions and Trending Stories-->
<h1>Blogs - Bol News</h1>
<p>Our blog section features expert analysis, opinion pieces, and in-depth commentary across news, culture, technology, and lifestyle.</p>
<p><strong>Purpose:</strong> Share insights from experienced journalists and thought leaders. · Provide additional context to major news stories. · Encourage informed discussions among readers.</p>
<p><strong>Note:</strong> Blogs are opinion-driven content and are clearly labeled as such; they do not represent Bol News editorial policy.</p>'
WHERE `Id` = 1 AND (`BlogsContent` IS NULL OR `BlogsContent` = '');

-- branded-content
UPDATE `SiteProfiles` SET `BrandedContent` = '<!--seo-title: BOL News Branded Content-->
<h1>Branded Content - Bol News</h1>
<p>Branded Content at Bol News refers to articles, videos, or other media created in partnership with brands or sponsors. All branded content is clearly labeled to maintain transparency and reader trust.</p>
<p><strong>Key Principles:</strong> Transparency: Labeled as “Sponsored” or “Paid Content.” · Editorial Independence: Final decisions rest with our editorial team. · Formats: Sponsored articles, native advertorials, custom videos, and event coverage. · Reporting: Partners receive performance metrics without compromising editorial integrity.</p>
<h2>Branded Content</h2>
<p>No content found.</p>'
WHERE `Id` = 1 AND (`BrandedContent` IS NULL OR `BrandedContent` = '');

-- editorial-policy
UPDATE `SiteProfiles` SET `EditorialPolicyContent` = '<!--seo-title: BOL News Editorial Policy - Ethics, Standards and Accuracy-->
<h1>Editorial Policy - Bol News</h1>
<p>Bol News follows strict editorial standards to ensure accuracy, impartiality, and accountability.</p>
<p><strong>Principles:</strong> Accuracy &amp; Verification: Facts are checked before publication. · Impartiality &amp; Balance: News is unbiased; opinion is clearly labeled. · News vs Opinion vs Branded Content: Transparent labeling maintains reader trust. · Corrections &amp; Clarifications: Mistakes are promptly corrected. · Conflict of Interest: Editors and reporters disclose interests and avoid biased reporting. · Sensitive Coverage: Ethical treatment of minors, victims, and vulnerable subjects.</p>'
WHERE `Id` = 1 AND (`EditorialPolicyContent` IS NULL OR `EditorialPolicyContent` = '');

-- privacy
UPDATE `SiteProfiles` SET `PrivacyPolicyContent` = '<!--seo-title: BOL News Privacy Policy - Data Protection and Privacy-->
<h1>Privacy Policy - Bol News</h1>
<p>We respect the privacy of our online visitors as our own and have made it a primary concern. We collect and store visitor information to improve customer services and the quality of the website. We do not rent or sell visitor or client information collected online.</p>
<h2>Purpose</h2>
<p>This policy describes why we collect personal information about visitors, how we use it, and the circumstances in which we share it with third parties.</p>
<h2>Collection of Personal Information</h2>
<p>We collect a range of information for different purposes. The types of information depend on the visitor relationship with us.</p>
<h2>General Queries and Comments</h2>
<ul><li>Name</li><li>Email</li><li>Phone/Cell Number</li><li>Address</li><li>City</li><li>Country</li></ul>
<h2>Vendors &amp; Business Associates</h2>
<ul><li>Company Information</li><li>Emergency Contact Information</li></ul>
<h2>Job Seekers</h2>
<ul><li>Identification Information</li></ul>'
WHERE `Id` = 1 AND (`PrivacyPolicyContent` IS NULL OR `PrivacyPolicyContent` = '');

-- terms-of-service
UPDATE `SiteProfiles` SET `TermsOfServiceContent` = '<!--seo-title: BOL News Terms of Service - Website Use and Legal Terms-->
<h1>Terms of Service - Bol News</h1>
<p>These Terms govern your use of Bol News websites, apps, and services. By accessing our services, you agree to:</p>
<ul><li>Use the website lawfully and responsibly.</li><li>Respect intellectual property rights; do not copy or redistribute content without permission.</li><li>Avoid posting offensive or illegal material.</li><li>Accept that Bol News is not liable for errors or third-party content.</li><li>Understand that Terms may be updated; continued use constitutes agreement.</li></ul>'
WHERE `Id` = 1 AND (`TermsOfServiceContent` IS NULL OR `TermsOfServiceContent` = '');

-- main menu: the VIDEOS and URDU links production has always shown after the categories
UPDATE `SiteProfiles` SET `NavigationExtraLinks` = 'VIDEOS|/category/videos
URDU|https://urdu.bolnews.com'
WHERE `Id` = 1 AND (`NavigationExtraLinks` IS NULL OR `NavigationExtraLinks` = '');
