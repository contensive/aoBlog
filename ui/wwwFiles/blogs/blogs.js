//
// Email Subscribe
//
function blogInitEmailSubscribe() {
	jQuery('#blogSidebarEmailSubscribe').click(function () {
		fetch(`/blogSubscribeByEmailHandler?email=${encodeURIComponent(jQuery('#blogSubscribeEmail').val())}&blogid=${encodeURIComponent(jQuery('#blogId').val())}`)
			.then(function (r) { return r.text(); })
			.then(blogEmailSubscribeCallback);
		return false;
	});
}
function blogEmailSubscribeCallback(response) {
	if (response.substring(0, 2) == 'OK') {
		jQuery('#blogSidebarEmailCell .blogSidebarCellInputCaption').html('You are subscribed to this blog.');
		jQuery('#blogSidebarEmailCell .blogSidebarCellInput').remove();
		jQuery('#blogSidebarEmailCell .blogSidebarCellButton').remove();
	}
}
//
// Search Form Submit
//
function blogInitSearch() {
	jQuery('#blogSidebarSearch').on('click', function (e) {
		e.preventDefault();
		jQuery('#blogSidebarSearchForm').submit();
	});
}
//
// Initialize all blog handlers
//
function blogInit() {
	blogInitEmailSubscribe();
	blogInitSearch();
	blogInitImageDragDrop();
}
//
// Image Drag-and-Drop Placement
//
function blogInitImageDragDrop() {
	var draggables = document.querySelectorAll('[data-blog-image-id][draggable="true"]');
	var dropZones = document.querySelectorAll('.blogImageDropZone');
	//
	// -- check for a pending image placement from a previous add-image modal
	var pending = sessionStorage.getItem('blogPendingImagePlace');
	if (pending) {
		sessionStorage.removeItem('blogPendingImagePlace');
		try {
			var placement = JSON.parse(pending);
			var remainingEl = document.querySelector('.blogRemainingImages [data-blog-image-id]');
			if (remainingEl) {
				var newImageId = remainingEl.getAttribute('data-blog-image-id');
				fetch(`/blogImagePlaceHandler?postId=${encodeURIComponent(placement.postId)}&imageId=${encodeURIComponent(newImageId)}&insertPosition=${encodeURIComponent(placement.position)}`)
					.then(function (r) { return r.text(); })
					.then(function (response) {
						if (response.substring(0, 2) === 'OK') {
							window.location.reload();
						}
					});
			}
		} catch (e) { /* ignore parse errors */ }
	}
	//
	if (dropZones.length === 0) { return; }
	//
	draggables.forEach(function (el) {
		el.addEventListener('dragstart', function (e) {
			e.dataTransfer.setData('text/plain', el.getAttribute('data-blog-image-id'));
			e.dataTransfer.effectAllowed = 'move';
			el.classList.add('dragging');
		});
		el.addEventListener('dragend', function () {
			el.classList.remove('dragging');
			dropZones.forEach(function (dz) {
				dz.classList.remove('dragover');
			});
		});
	});
	//
	dropZones.forEach(function (dz) {
		dz.addEventListener('dragover', function (e) {
			e.preventDefault();
			e.dataTransfer.dropEffect = 'move';
			dz.classList.add('dragover');
		});
		dz.addEventListener('dragleave', function () {
			dz.classList.remove('dragover');
		});
		dz.addEventListener('drop', function (e) {
			e.preventDefault();
			dz.classList.remove('dragover');
			var imageId = e.dataTransfer.getData('text/plain');
			var postId = dz.getAttribute('data-post-id');
			var insertPosition = dz.getAttribute('data-drop-position');
			//
			if (!imageId || !postId) { return; }
			//
			dz.innerHTML = '<span>Placing image...</span>';
			//
			fetch(`/blogImagePlaceHandler?postId=${encodeURIComponent(postId)}&imageId=${encodeURIComponent(imageId)}&insertPosition=${encodeURIComponent(insertPosition)}`)
				.then(function (r) { return r.text(); })
				.then(function (response) {
					if (response.substring(0, 2) === 'OK') {
						window.location.reload();
					} else {
						dz.innerHTML = '<span style="color:red">Failed to place image</span>';
						setTimeout(function () {
							dz.innerHTML = '<span>+ New Image or Drag Image here</span>';
						}, 3000);
					}
				});
		});
		//
		// -- click to add a new image (same as the Add Image button at the bottom)
		dz.addEventListener('click', function () {
			var addBtn = document.querySelector('.blogAddImage .addNewItemTag');
			if (addBtn) {
				sessionStorage.setItem('blogPendingImagePlace', JSON.stringify({
					postId: dz.getAttribute('data-post-id'),
					position: dz.getAttribute('data-drop-position')
				}));
				addBtn.click();
			}
		});
	});
}
if (document.readyState === 'loading') {
	document.addEventListener('DOMContentLoaded', blogInit);
} else {
	blogInit();
}
//
//----------
//
function blogNewRow() {
	var RLTable = document.getElementById('UploadInsert');
	var CountElement = document.getElementById('LibraryUploadCount');
	var tCols, tRows, NewRowNumber;
	var RowCnt = RLTable.rows.length;
	var NewRow, NewRow2, NewRow3, NewRow4, NewRow5, NewCell;
	if (RLTable) {
		NewRowNumber = parseInt(CountElement.value) + 1;
		CountElement.value = NewRowNumber;
		tRows = RLTable.getElementsByTagName("TR");
		//
		//  put in a rule so rows dont run together
		//
		NewRow = RLTable.insertRow(RowCnt);
		NewCell = NewRow.insertCell(0);
		NewCell.innerHTML = '<hr>';
		//
		//  order
		//
		NewRow2 = RLTable.insertRow(RowCnt + 1);
		NewCell = NewRow2.insertCell(0);
		NewCell.innerHTML = `Order<br><INPUT TYPE="Text" NAME="LibraryOrder.${NewRowNumber}" SIZE="2" value="${parseInt(NewRowNumber)}">`;
		//
		//  image
		//
		NewRow3 = RLTable.insertRow(RowCnt + 2);
		NewCell = NewRow3.insertCell(0);
		NewCell.innerHTML = `Image<br><INPUT TYPE="file" name="LibraryUpload.${NewRowNumber}">`;
		//
		//  name
		//
		NewRow4 = RLTable.insertRow(RowCnt + 3);
		NewCell = NewRow4.insertCell(0);
		NewCell.innerHTML = `Name<br><INPUT TYPE="Text" NAME="LibraryName.${NewRowNumber}" SIZE="30">`;
		//
		//  description
		//
		NewRow5 = RLTable.insertRow(RowCnt + 4);
		NewCell = NewRow5.insertCell(0);
		NewCell.innerHTML = `Description<br><TEXTAREA NAME="LibraryDescription.${NewRowNumber}" ROWS="5" COLS="50"></TEXTAREA>`;
	}
}
