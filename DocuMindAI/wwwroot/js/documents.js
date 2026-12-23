$(document).ready(function () {

    let csrfToken = $('input[name="__RequestVerificationToken"]')
        .first().val();

    $("#uploadButton").click(function () {

        let file = $("#pdfFile")[0].files[0];

        if (!file) {
            alert("Please select a PDF file.");
            return;
        }

        if (file.type !== "application/pdf" &&
            !file.name.toLowerCase().endsWith(".pdf")) {
            alert("Only PDF files are allowed.");
            return;
        }

        let formData = new FormData();

        formData.append("file", file);

        $("#uploadBarContainer").removeClass("d-none");
        $("#uploadProgress").removeClass("d-none");

        $("#uploadButton").prop("disabled", true);

        $.ajax({
            url: "/Documents/Upload",
            type: "POST",
            data: formData,
            processData: false,
            contentType: false,

            headers: {
                "RequestVerificationToken": csrfToken
            },

            xhr: function () {

                let xhr = new window.XMLHttpRequest();

                xhr.upload.addEventListener("progress", function (e) {

                    if (e.lengthComputable) {

                        let percent = Math.round(
                            (e.loaded / e.total) * 100
                        );

                        $("#uploadBar")
                            .css("width", percent + "%")
                            .text(percent + "%");
                    }

                });

                return xhr;
            },

            success: function (response) {

                $("#uploadMessage").html(
                    '<div class="alert alert-success">' +
                    response.message +
                    '</div>'
                );

                setTimeout(function () {
                    location.reload();
                }, 1200);
            },

            error: function (xhr) {

                let message = xhr.responseJSON?.message
                    || "Upload failed.";

                $("#uploadMessage").html(
                    '<div class="alert alert-danger">' +
                    message +
                    '</div>'
                );
            },

            complete: function () {
                $("#uploadButton").prop("disabled", false);
            }
        });
    });

    // Delete document
    $(".delete-document").click(function () {

        if (!confirm("Are you sure you want to delete this document?"))
            return;

        let id = $(this).data("id");

        $.ajax({
            url: "/Documents/Delete?id=" + id,
            type: "POST",

            headers: {
                "RequestVerificationToken": csrfToken
            },

            success: function () {
                $('tr[data-id="' + id + '"]').remove();
            },

            error: function () {
                alert("Unable to delete document.");
            }
        });
    });

});
$(document).ready(function () {

    const sessionId = $("#sessionId").val();

    const csrfToken = $('input[name="__RequestVerificationToken"]')
        .first().val();

    function escapeHtml(text) {
        return $("<div>").text(text).html();
    }

    function addMessage(role, message) {

        let cssClass = role === "user"
            ? "user-message"
            : "assistant-message";

        let html = `
            <div class="${cssClass}">
                <div class="message-content">
                    ${escapeHtml(message).replace(/\n/g, "<br>")}
                </div>
            </div>
        `;

        $("#chatWindow").append(html);

        $("#chatWindow").scrollTop(
            $("#chatWindow")[0].scrollHeight
        );
    }

    function addSources(sources) {

        if (!sources || sources.length === 0)
            return;

        let html = `
            <div class="source-container">
                <strong>Sources</strong>
        `;

        sources.forEach(function (source) {

            html += `
                <div class="source-item">
                    <i class="bi bi-file-pdf text-danger"></i>
                    ${escapeHtml(source.fileName)}
                    <span>Page ${source.pageNumber}</span>
                    <p>${escapeHtml(source.excerpt)}</p>
                </div>
            `;
        });

        html += "</div>";

        $("#chatWindow").append(html);
    }

    function sendMessage() {

        let question = $("#questionInput").val().trim();

        if (!question)
            return;

        let documentId = $("#documentSelector").val();

        addMessage("user", question);

        $("#questionInput").val("");

        $("#sendButton").prop("disabled", true);

        let loading = $(
            '<div class="assistant-message loading-message">' +
            'DocuMind is thinking...' +
            '</div>'
        );

        $("#chatWindow").append(loading);

        $.ajax({
            url: "/Chat/Ask",
            type: "POST",
            contentType: "application/json",

            headers: {
                "RequestVerificationToken": csrfToken
            },

            data: JSON.stringify({
                sessionId: sessionId,
                documentId: documentId || null,
                question: question
            }),

            success: function (response) {

                $(".loading-message").remove();

                addMessage("assistant", response.answer);

                addSources(response.sources);
            },

            error: function (xhr) {

                $(".loading-message").remove();

                addMessage(
                    "assistant",
                    xhr.responseJSON?.message ||
                    "Something went wrong. Please try again."
                );
            },

            complete: function () {
                $("#sendButton").prop("disabled", false);
                $("#questionInput").focus();
            }
        });
    }

    $("#sendButton").click(sendMessage);

    $("#questionInput").on("keydown", function (e) {

        if (e.key === "Enter" && !e.shiftKey) {
            e.preventDefault();
            sendMessage();
        }
    });

    $(".suggestion").click(function () {
        $("#questionInput").val($(this).text());
        sendMessage();
    });

});